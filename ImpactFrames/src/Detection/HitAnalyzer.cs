using System;
using System.Collections.Generic;

using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.AI;
using Il2CppSLZ.Marrow.Combat;
using Il2CppSLZ.Marrow.PuppetMasta;

using ImpactFrames.Settings;

using UnityEngine;

namespace ImpactFrames.Detection
{
    /// <summary>
    /// Turns raw combat events (every <see cref="Attack"/> the game delivers) into impact frame requests.
    ///
    /// Pipeline:
    ///   1. Cheap filters: mod enabled, attack caused by the local player, target is a (living) NPC.
    ///   2. Classification:
    ///        - Piercing attacks are grouped into "blasts" (all pellets of one shot arrive within a few
    ///          milliseconds). Enough pellets on NPCs = shotgun blast. A lone bullet can still be a heavy hit.
    ///        - Blunt attacks next to an empty, fast-moving player hand = punch (speed from the physics hand).
    ///        - Blunt/sharp attacks while the player swings a held object fast = melee.
    ///        - Anything the player caused that does a large share of the NPC's health = heavy hit.
    ///   3. The last hit on each NPC is remembered for a moment, so an NPC dying right after it turns into a
    ///      killing blow (BoneLib's AIBrain.OnDeath hook).
    ///
    /// Repeat protection: one punch swing triggers once (the hand re-arms after slowing down), one blast
    /// triggers once, one kill triggers once, and the director enforces a global cooldown on top.
    /// </summary>
    public static class HitAnalyzer
    {
        // Il2CppSLZ.Marrow.Data.AttackType values (verified against compiled LabFusion code).
        private const int AttackPiercing = 1;
        private const int AttackBlunt = 2;

        /// <summary>Pellets of one shot arriving within this many real seconds of the first are one blast.</summary>
        private const float BurstWindow = 0.075f;

        /// <summary>Max distance from the fist to the reported hit point for a hit to count as a punch.</summary>
        private const float PunchReach = 0.45f;

        /// <summary>Max distance from the fist to the hit collider's pivot (used when no hit point is reported).</summary>
        private const float ColliderReach = 0.7f;

        /// <summary>An NPC dying within this long after your hit counts as your killing blow.</summary>
        private const float KillWindow = 0.35f;

        private struct HitRecord
        {
            public float Time;
            public ImpactKind Kind;
            public float Power;
        }

        private sealed class Blast
        {
            public bool Open;
            public bool Consumed;
            public float Start;
            public int Pellets;
            public float Damage;
            public float RelativeDamage;
            public bool RelativeKnown = true;
            public float MaxSingleDamage;
            public float MaxSingleRelative = -1f;
            public readonly List<AIBrain> Targets = new List<AIBrain>(4);

            public void Reset(float now)
            {
                Open = true;
                Consumed = false;
                Start = now;
                Pellets = 0;
                Damage = 0f;
                RelativeDamage = 0f;
                RelativeKnown = true;
                MaxSingleDamage = 0f;
                MaxSingleRelative = -1f;
                Targets.Clear();
            }
        }

        private static readonly Blast _blast = new Blast();
        private static readonly Dictionary<IntPtr, HitRecord> _lastHits = new Dictionary<IntPtr, HitRecord>(32);
        private static readonly Dictionary<IntPtr, float> _lastTriggerOnBrain = new Dictionary<IntPtr, float>(32);
        private static readonly List<IntPtr> _pruneBuffer = new List<IntPtr>(32);

        // TakeDamage is usually called from inside ReceiveAttack for the same hit; count each hit once.
        private static int _receiveDepth;
        private static int _lastFrame = -1;
        private static IntPtr _lastAttack;
        private static float _lastAttackDamage;
        private static float _nextPrune;

        public static void Reset()
        {
            _blast.Open = false;
            _blast.Targets.Clear();
            _lastHits.Clear();
            _lastTriggerOnBrain.Clear();
            _receiveDepth = 0;
            _lastAttack = IntPtr.Zero;
        }

        // ------------------------------------------------------------------ hook entry points

        public static void OnReceiveAttackPrefix(ImpactProperties target, Attack attack)
        {
            _receiveDepth++;

            try
            {
                Process(attack, null);
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"ReceiveAttack analysis failed: {e}");
            }
        }

        public static void OnReceiveAttackPostfix()
        {
            if (_receiveDepth > 0)
                _receiveDepth--;
        }

        public static void OnTakeDamagePrefix(SubBehaviourHealth health, Attack attack)
        {
            // Already handled by the enclosing ReceiveAttack.
            if (_receiveDepth > 0)
                return;

            try
            {
                Process(attack, health);
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"TakeDamage analysis failed: {e}");
            }
        }

        public static void OnPlayerGunFired()
        {
            // A new shot starts a new blast; close out the previous one first.
            if (_blast.Open)
                FinalizeBlast();
        }

        public static void OnBrainDied(AIBrain brain)
        {
            if (brain == null)
                return;

            NpcResolver.MarkDead(brain);

            if (!ImpactSettings.Enabled || !ImpactSettings.KillingBlows)
                return;

            IntPtr key = brain.Pointer;
            float now = Time.unscaledTime;

            if (!_lastHits.TryGetValue(key, out var hit) || now - hit.Time > KillWindow)
                return;

            _lastHits.Remove(key);

            // The hit that killed already played a sequence on this NPC.
            if (_lastTriggerOnBrain.TryGetValue(key, out float last) && now - last < 0.75f)
                return;

            var evt = new ImpactEvent
            {
                Kind = ImpactKind.KillingBlow,
                SoundKind = hit.Kind,
                Power = Math.Max(0.4f, hit.Power),
                Detail = $"killing blow ({hit.Kind})",
            };
            evt.Targets.Add(brain);
            Dispatch(evt);
        }

        public static void OnBrainResurrected(AIBrain brain) => NpcResolver.MarkAlive(brain);

        /// <summary>Called once per frame after all physics/gameplay updates.</summary>
        public static void LateUpdate()
        {
            _receiveDepth = 0;

            float now = Time.unscaledTime;

            if (_blast.Open)
            {
                if (!_blast.Consumed && TryTriggerShotgun())
                    _blast.Consumed = true;

                if (now - _blast.Start > BurstWindow)
                    FinalizeBlast();
            }

            if (now >= _nextPrune)
            {
                _nextPrune = now + 2f;
                Prune(_lastHits, now, 2f);
                PruneTimes(_lastTriggerOnBrain, now, 5f);
            }
        }

        // ------------------------------------------------------------------ analysis

        private static void Process(Attack attack, SubBehaviourHealth health)
        {
            if (!ImpactSettings.Enabled || attack == null)
                return;

            int frame = Time.frameCount;
            IntPtr attackPtr = attack.Pointer;
            float damage = attack.damage;

            // Same attack object, same damage, same frame = same hit seen through a second hook.
            if (frame == _lastFrame && attackPtr == _lastAttack && damage == _lastAttackDamage)
                return;

            _lastFrame = frame;
            _lastAttack = attackPtr;
            _lastAttackDamage = damage;

            int type = (int)attack.attackType;
            bool fromPlayer = PlayerTracker.HasRig && PlayerTracker.IsLocalProxy(attack.proxy);

            // Bullets have to be ours; blunt hits are also accepted when one of our hands is right there.
            if (!fromPlayer && type == AttackPiercing)
                return;

            if (!PlayerTracker.HasRig)
                return;

            Collider collider = attack.collider;

            AIBrain brain = health != null ? NpcResolver.FromHealth(health) : NpcResolver.FromCollider(collider);
            if (brain == null)
                return;

            if (ImpactSettings.IgnoreDeadNpcs && NpcResolver.IsLongDead(brain))
                return;

            if (health == null)
                health = NpcResolver.GetHealth(brain);

            float maxHealth = NpcResolver.GetMaxHealth(health);
            float relative = maxHealth > 0f ? damage / maxHealth : -1f;

            if (type == AttackPiercing)
            {
                OnBulletHit(brain, damage, relative);
                return;
            }

            OnContactHit(attack, collider, brain, type, damage, relative, fromPlayer);
        }

        private static void OnBulletHit(AIBrain brain, float damage, float relative)
        {
            float now = Time.unscaledTime;

            if (_blast.Open && now - _blast.Start > BurstWindow)
                FinalizeBlast();

            if (!_blast.Open)
                _blast.Reset(now);

            _blast.Pellets++;
            _blast.Damage += damage;
            _blast.MaxSingleDamage = Math.Max(_blast.MaxSingleDamage, damage);

            if (relative >= 0f)
            {
                _blast.RelativeDamage += relative;
                _blast.MaxSingleRelative = Math.Max(_blast.MaxSingleRelative, relative);
            }
            else
            {
                _blast.RelativeKnown = false;
            }

            if (!ContainsBrain(_blast.Targets, brain))
                _blast.Targets.Add(brain);

            Remember(brain, _blast.Pellets >= 2 ? ImpactKind.Shotgun : ImpactKind.HeavyHit, 0.3f);

            if (ImpactSettings.DebugLogging)
                ImpactLog.Debug($"Bullet hit {Name(brain)}: damage {damage:0.###}{RelText(relative)}, blast pellets {_blast.Pellets}, blast damage {_blast.Damage:0.###}");
        }

        private static void OnContactHit(Attack attack, Collider collider, AIBrain brain, int type, float damage, float relative, bool fromPlayer)
        {
            float now = Time.unscaledTime;

            Vector3 origin = attack.origin;
            bool hasOrigin = origin.x != 0f || origin.y != 0f || origin.z != 0f;
            Vector3 colliderPos = default;
            bool hasCollider = false;

            if (collider != null)
            {
                colliderPos = collider.transform.position;
                hasCollider = true;
            }

            PlayerTracker.HandState punchHand = null;
            float punchSpeed = 0f;
            float swingSpeed = 0f;
            bool weaponHandNear = false;

            foreach (var state in Hands())
            {
                if (state.Hand == null || state.Hand.WasCollected)
                    continue;

                float peak = state.Peak(now, PlayerTracker.SpeedWindow);
                bool holding = PlayerTracker.IsHoldingSomething(state);

                if (holding)
                {
                    swingSpeed = Math.Max(swingSpeed, peak);
                    weaponHandNear |= IsNear(PlayerTracker.HandPosition(state), origin, hasOrigin, colliderPos, hasCollider, 1.6f);
                    continue;
                }

                if (!IsNear(PlayerTracker.HandPosition(state), origin, hasOrigin, colliderPos, hasCollider, 1f))
                    continue;

                if (punchHand == null || peak > punchSpeed)
                {
                    punchHand = state;
                    punchSpeed = peak;
                }
            }

            bool attributable = fromPlayer || punchHand != null || weaponHandNear;
            if (!attributable)
                return;

            if (ImpactSettings.DebugLogging)
            {
                ImpactLog.Debug($"Contact hit {Name(brain)}: type {type}, damage {damage:0.###}{RelText(relative)}, fromPlayer {fromPlayer}, " +
                                $"fist {(punchHand != null ? punchSpeed.ToString("0.0") + " m/s" : "-")}, swing {swingSpeed:0.0} m/s");
            }

            // Punch: an empty hand at the point of impact (and not a faster-moving weapon right next to it).
            bool isPunch = punchHand != null && (!weaponHandNear || (type == AttackBlunt && punchSpeed >= swingSpeed));

            if (isPunch)
            {
                float threshold = ImpactSettings.PunchThreshold;
                float power = Saturate((punchSpeed - threshold) / threshold) + DamageBonus(damage, relative);

                Remember(brain, ImpactKind.Punch, Saturate(power));

                if (!ImpactSettings.PunchEnabled || punchHand.Spent || punchSpeed < threshold)
                    return;

                punchHand.Spent = true;

                var evt = new ImpactEvent
                {
                    Kind = ImpactKind.Punch,
                    SoundKind = ImpactKind.Punch,
                    Power = Saturate(power),
                    Detail = $"fist {punchSpeed:0.0} m/s, damage {damage:0.###}{RelText(relative)}",
                };
                evt.Targets.Add(brain);
                Dispatch(evt);
                return;
            }

            // Melee: a held object swung hard.
            float meleeThreshold = ImpactSettings.MeleeThreshold;
            float meleePower = Saturate((swingSpeed - meleeThreshold) / meleeThreshold) + DamageBonus(damage, relative);
            Remember(brain, ImpactKind.Melee, Saturate(meleePower));

            if (ImpactSettings.ImpactEnabled && swingSpeed >= meleeThreshold && (fromPlayer || weaponHandNear))
            {
                var evt = new ImpactEvent
                {
                    Kind = ImpactKind.Melee,
                    SoundKind = ImpactKind.Melee,
                    Power = Saturate(meleePower),
                    Detail = $"swing {swingSpeed:0.0} m/s, damage {damage:0.###}{RelText(relative)}",
                };
                evt.Targets.Add(brain);
                Dispatch(evt);
                return;
            }

            // Anything else we caused (thrown props, slow but brutal hits) that does a lot of damage.
            if (ImpactSettings.ImpactEnabled && fromPlayer && IsHeavy(damage, relative, out float heavyPower))
            {
                var evt = new ImpactEvent
                {
                    Kind = ImpactKind.HeavyHit,
                    SoundKind = ImpactKind.HeavyHit,
                    Power = heavyPower,
                    Detail = $"damage {damage:0.###}{RelText(relative)}",
                };
                evt.Targets.Add(brain);
                Dispatch(evt);
            }
        }

        private static bool TryTriggerShotgun()
        {
            if (!ImpactSettings.ShotgunEnabled)
                return false;

            int threshold = ImpactSettings.ShotgunPelletThreshold;
            if (_blast.Pellets < threshold)
                return false;

            float damageThreshold = ImpactSettings.ShotgunDamageThreshold;
            if (damageThreshold > 0f && _blast.Damage < damageThreshold)
                return false;

            float power = (_blast.Pellets - threshold) / (threshold * 1.5f);

            if (_blast.RelativeKnown)
                power += _blast.RelativeDamage * 0.5f;
            else if (damageThreshold > 0f)
                power += (_blast.Damage - damageThreshold) / damageThreshold * 0.5f;

            power += (_blast.Targets.Count - 1) * 0.15f;

            var evt = new ImpactEvent
            {
                Kind = ImpactKind.Shotgun,
                SoundKind = ImpactKind.Shotgun,
                // A shotgun blast that qualifies is always a big moment.
                Power = Math.Max(0.35f, Saturate(power)),
                Detail = $"{_blast.Pellets} pellets on {_blast.Targets.Count} NPC(s), damage {_blast.Damage:0.###}",
            };
            evt.Targets.AddRange(_blast.Targets);

            Dispatch(evt);
            return true;
        }

        private static void FinalizeBlast()
        {
            _blast.Open = false;

            if (_blast.Consumed)
                return;

            // Late pellets may have pushed it over the threshold.
            if (TryTriggerShotgun())
                return;

            // Not a shotgun blast; was it one devastating bullet?
            if (!ImpactSettings.ImpactEnabled)
                return;

            float relative = _blast.RelativeKnown ? _blast.MaxSingleRelative : -1f;

            if (IsHeavy(_blast.MaxSingleDamage, relative, out float power))
            {
                var evt = new ImpactEvent
                {
                    Kind = ImpactKind.HeavyHit,
                    SoundKind = ImpactKind.HeavyHit,
                    Power = power,
                    Detail = $"heavy shot, damage {_blast.MaxSingleDamage:0.###}{RelText(relative)}",
                };
                evt.Targets.AddRange(_blast.Targets);
                Dispatch(evt);
            }
        }

        private static bool IsHeavy(float damage, float relative, out float power)
        {
            power = 0f;

            if (relative >= 0f)
            {
                float threshold = ImpactSettings.RelativeDamageThreshold;
                if (relative < threshold)
                    return false;

                power = Saturate(0.25f + (relative - threshold) / threshold);
                return true;
            }

            float raw = ImpactSettings.RawDamageThreshold;
            if (raw <= 0f || damage < raw)
                return false;

            power = Saturate(0.25f + (damage - raw) / raw);
            return true;
        }

        private static float DamageBonus(float damage, float relative)
        {
            if (relative >= 0f)
                return Saturate(relative) * 0.35f;

            float raw = ImpactSettings.RawDamageThreshold;
            if (raw > 0f)
                return Saturate(damage / raw) * 0.25f;

            return 0f;
        }

        private static void Dispatch(ImpactEvent evt)
        {
            var director = ImpactFramesMod.Director;
            if (director == null)
                return;

            if (!director.Request(evt))
            {
                if (ImpactSettings.DebugLogging)
                    ImpactLog.Debug($"Skipped (cooldown/busy): {evt}");

                return;
            }

            float now = Time.unscaledTime;
            foreach (var brain in evt.Targets)
            {
                if (brain != null)
                    _lastTriggerOnBrain[brain.Pointer] = now;
            }
        }

        // ------------------------------------------------------------------ helpers

        private static IEnumerable<PlayerTracker.HandState> Hands()
        {
            yield return PlayerTracker.Left;
            yield return PlayerTracker.Right;
        }

        private static bool IsNear(Vector3 hand, Vector3 origin, bool hasOrigin, Vector3 colliderPos, bool hasCollider, float reachScale)
        {
            if (hasOrigin && Distance(hand, origin) <= PunchReach * reachScale)
                return true;

            return hasCollider && Distance(hand, colliderPos) <= ColliderReach * reachScale;
        }

        private static void Remember(AIBrain brain, ImpactKind kind, float power)
        {
            _lastHits[brain.Pointer] = new HitRecord { Time = Time.unscaledTime, Kind = kind, Power = power };
        }

        private static bool ContainsBrain(List<AIBrain> list, AIBrain brain)
        {
            IntPtr ptr = brain.Pointer;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Pointer == ptr)
                    return true;
            }

            return false;
        }

        private static void Prune(Dictionary<IntPtr, HitRecord> map, float now, float maxAge)
        {
            _pruneBuffer.Clear();
            foreach (var pair in map)
            {
                if (now - pair.Value.Time > maxAge)
                    _pruneBuffer.Add(pair.Key);
            }

            foreach (var key in _pruneBuffer)
                map.Remove(key);
        }

        private static void PruneTimes(Dictionary<IntPtr, float> map, float now, float maxAge)
        {
            _pruneBuffer.Clear();
            foreach (var pair in map)
            {
                if (now - pair.Value > maxAge)
                    _pruneBuffer.Add(pair.Key);
            }

            foreach (var key in _pruneBuffer)
                map.Remove(key);
        }

        private static float Distance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float y = a.y - b.y;
            float z = a.z - b.z;
            return MathF.Sqrt(x * x + y * y + z * z);
        }

        private static float Saturate(float v) => float.IsNaN(v) ? 0f : (v < 0f ? 0f : (v > 1f ? 1f : v));

        private static string RelText(float relative) => relative >= 0f ? $" ({relative * 100f:0}% of max HP)" : string.Empty;

        private static string Name(AIBrain brain)
        {
            try
            {
                return brain.gameObject.name;
            }
            catch
            {
                return "NPC";
            }
        }
    }
}
