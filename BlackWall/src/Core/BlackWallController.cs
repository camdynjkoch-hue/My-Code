using System;
using System.Collections.Generic;

using BlackWall.Effects;
using BlackWall.Input;
using BlackWall.Targeting;
using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Core
{
    /// <summary>
    /// The BlackWall ability.
    ///
    ///  Arm / disarm : right hand on the right side of the head (temple) + trigger.
    ///  Attack       : while armed, point the right hand at an NPC and double-tap the trigger.
    ///                 A red lightning beam travels to the target and defeats it on arrival.
    ///                 With no valid target the double-tap only fizzles, nothing is fired.
    ///
    /// Everything runs from MelonMod.OnUpdate. Subsystems (effects, post-processing, audio, targeting, kill) each run
    /// under their own <see cref="Guard"/>, so one failing after a game update can't take the others down.
    /// </summary>
    internal static class BlackWallController
    {
        private const float TempleOffsetRight = 0.09f;
        private const float TempleOffsetUp = 0.03f;
        private const float MinSideOffset = 0.02f;

        private struct Shot
        {
            public NpcEntry Npc;
            public Vector3 Offset;
            public float ArriveTime;
        }

        public static bool IsActive { get; private set; }

        private static readonly Rng _rng = new Rng(0x5EEDB1ACu ^ (uint)Environment.TickCount);
        private static readonly TriggerReader _trigger = new TriggerReader();

        private static readonly HandAura _aura = new HandAura();
        private static readonly SparkSystem _sparks = new SparkSystem();
        private static readonly GlitchSystem _glitch = new GlitchSystem();
        private static readonly TargetMarker _marker = new TargetMarker();
        private static readonly Atmosphere _atmosphere = new Atmosphere();
        private static readonly BlackWallAudio _audio = new BlackWallAudio();
        private static readonly List<BeamEffect> _beams = new List<BeamEffect>();
        private static readonly List<ImpactEffect> _impacts = new List<ImpactEffect>();
        private static readonly List<Shot> _shots = new List<Shot>();

        private static readonly Guard _fxGuard = new Guard("effects");
        private static readonly Guard _atmosphereGuard = new Guard("post-processing");
        private static readonly Guard _audioGuard = new Guard("audio");
        private static readonly Guard _targetGuard = new Guard("targeting");
        private static readonly Guard _killGuard = new Guard("kill");

        // Cached delegates so the per-frame guarded calls don't allocate.
        private static readonly Action _updateEffects = UpdateEffects;
        private static readonly Action _updateAtmosphere = UpdateAtmosphere;
        private static readonly Action _updateAudio = UpdateAudio;
        private static readonly Action _updateTargeting = UpdateTargeting;
        private static readonly Action _updateKills = UpdateKills;

        // Per-frame state.
        private static float _now;
        private static float _dt;
        private static Vector3 _headPosition;
        private static Vector3 _viewRight;
        private static Vector3 _handCenter;
        private static Vector3 _aimOrigin;
        private static Vector3 _aimDirection;
        private static bool _handAtTemple;

        private static TargetInfo _target;
        private static float _lastTapTime = -10f;
        private static bool _waitForRelease;
        private static bool _pendingMenuToggle;
        private static int _builtQuality = -1;
        private static bool _hooked;

        public static void Initialize()
        {
            if (_hooked)
                return;

            _hooked = true;
            NpcKiller.OnErased += position => _fxGuard.Run(() => AcquireImpact().PlayErase(position, _viewRight, _sparks, _glitch, _rng));
            BlackWallSettings.OnQualityChanged += () => _builtQuality = -1;
        }

        /// <summary>BoneMenu button (also the way to use the mod without the gesture).</summary>
        public static void RequestToggle() => _pendingMenuToggle = true;

        public static void Update()
        {
            _now = Time.unscaledTime;
            _dt = Math.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);

            if (!PlayerRefs.Refresh())
            {
                // No rig (loading, menus): drop everything quietly.
                if (IsActive)
                    SetActive(false, silent: true);

                _trigger.Reset();
                _target = default;
                return;
            }

            ReadPose();
            _trigger.Update(PlayerRefs.RightController);
            HandleInput();

            if (IsActive && !BlackWallSettings.Enabled)
                SetActive(false);

            _targetGuard.Run(_updateTargeting);
            _killGuard.Run(_updateKills);
            _fxGuard.Run(_updateEffects);
            _atmosphereGuard.Run(_updateAtmosphere);
            _audioGuard.Run(_updateAudio);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Pose & input
        // ------------------------------------------------------------------------------------------------------------

        private static void ReadPose()
        {
            Transform head = PlayerRefs.Head;
            Transform hand = PlayerRefs.RightHand.transform;
            Transform controller = PlayerRefs.RightController.transform;

            _headPosition = head.position;
            _viewRight = head.right;
            Vector3 headUp = head.up;

            Vector3 handPosition = hand.position;
            Vector3 controllerPosition = controller.position;

            // Temple zone on the right side of the head. Either the physics hand or the tracked controller counts,
            // so it still works if the physics hand is pushed back by the head's collider.
            Vector3 temple = V.Add(V.Add(_headPosition, _viewRight, TempleOffsetRight), headUp, TempleOffsetUp);
            float radius = BlackWallSettings.HeadTouchRadius;
            _handAtTemple = AtTemple(handPosition, temple, radius) || AtTemple(controllerPosition, temple, radius);

            _aimDirection = BlackWallSettings.AimMode switch
            {
                1 => hand.forward,
                2 => V.Normalize(V.Sub(handPosition, _headPosition)),
                _ => controller.forward,
            };

            float pitch = BlackWallSettings.AimPitchOffset;
            if (pitch != 0f)
                _aimDirection = V.RotateAround(_aimDirection, controller.right, -pitch);

            _aimDirection = V.Normalize(_aimDirection);
            _handCenter = V.Add(handPosition, _aimDirection, 0.03f);
            _aimOrigin = V.Add(handPosition, _aimDirection, 0.08f);
        }

        private static bool AtTemple(Vector3 point, Vector3 temple, float radius)
        {
            if (V.Distance(point, temple) > radius)
                return false;

            // Must actually be on the right side of the head, not in front of the face.
            return V.Dot(V.Sub(point, _headPosition), _viewRight) > MinSideOffset;
        }

        private static void HandleInput()
        {
            if (_pendingMenuToggle)
            {
                _pendingMenuToggle = false;
                SetActive(!IsActive);
            }

            if (_waitForRelease)
            {
                if (_trigger.Held)
                    return;

                _waitForRelease = false;
            }

            if (!_trigger.Pressed || !BlackWallSettings.Enabled)
                return;

            // The trigger belongs to whatever the hand is holding (guns!).
            if (PlayerRefs.RightHandIsHolding())
                return;

            if (_handAtTemple)
            {
                SetActive(!IsActive);
                _waitForRelease = true;  // this press must not count as the first tap of an attack
                _lastTapTime = -10f;
                return;
            }

            if (!IsActive)
                return;

            if (_now - _lastTapTime <= BlackWallSettings.DoubleTapWindow)
            {
                _lastTapTime = -10f;
                TryFire();
            }
            else
            {
                _lastTapTime = _now;
                _aura.Charge();
            }
        }

        private static bool IsCharged => IsActive && _now - _lastTapTime <= BlackWallSettings.DoubleTapWindow;

        // ------------------------------------------------------------------------------------------------------------
        // Mode
        // ------------------------------------------------------------------------------------------------------------

        private static void SetActive(bool active, bool silent = false)
        {
            if (IsActive == active)
                return;

            IsActive = active;
            _lastTapTime = -10f;
            _target = default;

            _aura.SetArmed(active);
            _atmosphere.SetActive(active && BlackWallSettings.PostProcessing);
            _audio.SetHum(active);

            if (active)
            {
                _targetGuard.Run(() => NpcRegistry.Tick(_now, force: true));
                _aura.Burst(1f);
                _atmosphere.Pulse(0.9f);
                _audioGuard.Run(_audio.PlayArm);
                _fxGuard.Run(() => _sparks.Emit(_handCenter, _aimDirection, 180f, 0.8f, 2.5f, 0.15f, 0.4f, 0.005f, 24, _rng));
                Log.Msg("BlackWall armed.");
            }
            else
            {
                _fxGuard.Run(_marker.Hide);
                if (!silent)
                    _audioGuard.Run(_audio.PlayDisarm);
                Log.Msg("BlackWall disarmed.");
            }
        }

        // ------------------------------------------------------------------------------------------------------------
        // Attack
        // ------------------------------------------------------------------------------------------------------------

        private static void UpdateTargeting()
        {
            if (!IsActive)
            {
                _target = default;
                return;
            }

            NpcRegistry.Tick(_now);
            _target = NpcTargeting.Find(_aimOrigin, _aimDirection, _now);
        }

        private static void TryFire()
        {
            NpcEntry npc = _target.Npc;

            // No (living) NPC under the aim: nothing is fired.
            if (npc == null || !NpcRegistry.Contains(npc) || !NpcRegistry.IsAlive(npc, _now))
            {
                _audioGuard.Run(_audio.PlayFizzle);
                _fxGuard.Run(() =>
                {
                    _sparks.Emit(_handCenter, _aimDirection, 50f, 0.3f, 0.9f, 0.05f, 0.15f, 0.003f, 6, _rng);
                    _glitch.Spawn(GlitchSystem.Kind.Dark, V.Add(_handCenter, _aimDirection, 0.08f), _viewRight, 0.08f, 0.01f, 0.08f, 0.01f);
                });
                return;
            }

            npc.PendingHit = true;

            float distance = V.Distance(_handCenter, V.Add(NpcRegistry.Center(npc), _target.LocalOffset));
            float travel = BeamEffect.TravelTime(distance);

            _shots.Add(new Shot { Npc = npc, Offset = _target.LocalOffset, ArriveTime = _now + travel });

            Vector3 offset = _target.LocalOffset;
            _fxGuard.Run(() =>
            {
                AcquireBeam().Launch(_handCenter, npc, offset, travel);
                _aura.Burst(1f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = V.Add(_handCenter, _rng.OnUnitSphere(), _rng.Range(0.05f, 0.2f));
                    _glitch.Spawn(GlitchSystem.Kind.Hot, p, _viewRight, _rng.Range(0.05f, 0.15f), 0.01f, 0.08f, 0.02f);
                }
            });

            _atmosphere.Pulse(0.55f);
            _audioGuard.Run(_audio.PlayZap);
            _target = default;
        }

        private static void UpdateKills()
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot shot = _shots[i];
                if (_now < shot.ArriveTime)
                    continue;

                _shots.RemoveAt(i);
                Hit(shot);
            }

            NpcKiller.Update(_now);
        }

        private static void Hit(Shot shot)
        {
            NpcEntry npc = shot.Npc;
            npc.PendingHit = false;

            if (npc.IsDestroyed)
                return;

            Vector3 point = V.Add(NpcRegistry.Center(npc), shot.Offset);
            Vector3 direction = V.Normalize(V.Sub(point, _handCenter));

            try
            {
                NpcKiller.Kill(npc, direction, _now);
            }
            catch (Exception e)
            {
                Log.ErrorOnce("kill-call", e);
            }

            _fxGuard.Run(() => AcquireImpact().Play(point, direction, npc, _viewRight, _sparks, _glitch, _rng));
            _atmosphere.Pulse(1.2f);
            _audioGuard.Run(() => _audio.PlayImpact(point));
        }

        // ------------------------------------------------------------------------------------------------------------
        // Effects
        // ------------------------------------------------------------------------------------------------------------

        private static void BuildEffects()
        {
            FxRoot.Ensure();

            int q = BlackWallSettings.EffectQuality;
            if (q != _builtQuality)
            {
                // Rebuild every pool at the new size.
                FxRoot.Destroy();
                FxRoot.Ensure();
                _beams.Clear();
                _impacts.Clear();
                _builtQuality = q;
            }

            _sparks.Build(q == 0 ? 24 : q == 1 ? 48 : 80);
            _glitch.Build(q == 0 ? 8 : q == 1 ? 14 : 22);
            _aura.Build(q == 0 ? 3 : q == 1 ? 5 : 7);
            _marker.Build();

            foreach (var beam in _beams)
                beam.Build(q + 2);

            foreach (var impact in _impacts)
                impact.Build(q);
        }

        private static BeamEffect AcquireBeam()
        {
            BuildEffects();

            foreach (var beam in _beams)
            {
                if (!beam.Busy)
                    return beam;
            }

            var created = new BeamEffect();
            created.Build(_builtQuality + 2);
            _beams.Add(created);
            return created;
        }

        private static ImpactEffect AcquireImpact()
        {
            BuildEffects();

            foreach (var impact in _impacts)
            {
                if (!impact.Busy)
                    return impact;
            }

            if (_impacts.Count >= 4)
            {
                _impacts[0].Stop();
                return _impacts[0];
            }

            var created = new ImpactEffect();
            created.Build(_builtQuality);
            _impacts.Add(created);
            return created;
        }

        private static void UpdateEffects()
        {
            bool anythingVisible = IsActive || _handAtTemple || _beams.Exists(b => b.Busy) || _impacts.Exists(i => i.Busy) || _aura.Armed;

            if (!anythingVisible && _builtQuality < 0)
                return; // nothing has ever been shown; don't create anything

            BuildEffects();

            _aura.SetHint(_handAtTemple && !IsActive && BlackWallSettings.Enabled);
            _aura.Update(_dt, _handCenter, _aimDirection, _viewRight, _now, _rng, _sparks, _glitch, BlackWallSettings.EffectQuality);

            foreach (var beam in _beams)
                beam.Update(_dt, _handCenter, _viewRight, _rng);

            foreach (var impact in _impacts)
                impact.Update(_dt, _viewRight, _rng, _glitch);

            _sparks.Update(_dt, _rng);
            _glitch.Update(_dt, _rng);

            if (IsActive && _target.IsValid && BlackWallSettings.TargetMarker)
            {
                Vector3 point = V.Add(NpcRegistry.Center(_target.Npc), _target.LocalOffset);
                _marker.Show(point, _headPosition, _handCenter, _target.Distance, IsCharged, _dt, _rng);
            }
            else
            {
                _marker.Hide();
            }
        }

        private static void UpdateAtmosphere()
        {
            _atmosphere.SetActive(IsActive && BlackWallSettings.PostProcessing);
            _atmosphere.Update(_dt, _rng);
        }

        private static void UpdateAudio()
        {
            if (!IsActive && _builtQuality < 0)
                return;

            FxRoot.Ensure();
            _audio.Build();
            _audio.Update(_dt, _handCenter);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------------------------------------------------

        /// <summary>Level loaded or unloaded: everything scene-bound is gone; reset to a clean, disarmed state.</summary>
        public static void OnLevelChanged()
        {
            IsActive = false;
            _target = default;
            _lastTapTime = -10f;
            _waitForRelease = false;
            _trigger.Reset();
            _shots.Clear();

            NpcRegistry.Clear();
            NpcKiller.Clear();

            Log.Safe("reset-atmosphere", _atmosphere.ResetNow);
            Log.Safe("reset-audio", _audio.StopAll);

            // Invalidate every effect object (they belong to the scene being torn down).
            FxRoot.Destroy();
            foreach (var beam in _beams)
                beam.Stop();
            foreach (var impact in _impacts)
                impact.Stop();
            _beams.Clear();
            _impacts.Clear();
            _aura.ResetState();
            _builtQuality = -1;

            _fxGuard.Reset();
            _atmosphereGuard.Reset();
            _audioGuard.Reset();
            _targetGuard.Reset();
            _killGuard.Reset();
        }
    }
}
