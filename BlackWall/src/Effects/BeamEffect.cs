using System;

using BlackWall.Targeting;
using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// The BlackWall strike: a thick red lightning bolt that races from the hand to the target, with a wide glow,
    /// forking branches, a dark chromatic ghost and a light riding its tip. It keeps tracking both the hand and the
    /// target's body while it travels, then crackles and fades. Purely visual: the hit itself is timed by the controller
    /// with the same travel time, so an effect failure can never cancel a kill.
    /// </summary>
    internal sealed class BeamEffect
    {
        private const int MainPoints = 33;
        private const int BranchPoints = 9;
        private const int MaxBranches = 4;

        public const float BaseTravelTime = 0.09f;
        public const float TravelTimePerMeter = 0.004f;
        private const float HoldTime = 0.22f;
        private const float FadeTime = 0.35f;

        private enum Phase { Idle, Travel, Hold, Fade }

        private FxLine _core;
        private FxLine _glow;
        private FxLine _ghost;
        private FxLine[] _branches = Array.Empty<FxLine>();
        private Light _light;
        private int _generation = -1;
        private int _branchCount;

        private Phase _phase = Phase.Idle;
        private float _phaseTime;
        private float _travelTime;
        private float _nextJitter;

        private NpcEntry _target;
        private Vector3 _targetOffset;
        private Vector3 _lastEnd;
        private Vector3 _lastStart;

        public bool Busy => _phase != Phase.Idle;

        public void Build(int branches)
        {
            if (_generation == FxRoot.Generation && _branchCount == branches)
                return;

            _generation = FxRoot.Generation;
            _branchCount = branches;

            _glow = new FxLine("Beam Glow", FxMat.Glow, MainPoints);
            _core = new FxLine("Beam Core", FxMat.Core, MainPoints);
            _ghost = new FxLine("Beam Ghost", FxMat.Void, MainPoints);

            _branches = new FxLine[Math.Min(branches, MaxBranches)];
            for (int i = 0; i < _branches.Length; i++)
                _branches[i] = new FxLine("Beam Branch", FxMat.Core, BranchPoints);

            _light = FxRoot.CreateLight("Beam Light", 4f);
        }

        public static float TravelTime(float distance) => BaseTravelTime + TravelTimePerMeter * distance;

        public void Launch(Vector3 start, NpcEntry target, Vector3 targetOffset, float travelTime)
        {
            _target = target;
            _targetOffset = targetOffset;
            _lastStart = start;
            _lastEnd = V.Add(NpcRegistry.Center(target), targetOffset);
            _travelTime = MathF.Max(0.01f, travelTime);

            _phase = Phase.Travel;
            _phaseTime = 0f;
            _nextJitter = 0f;
        }

        public void Update(float dt, Vector3 handCenter, Vector3 viewRight, Rng rng)
        {
            if (_phase == Phase.Idle)
                return;

            _phaseTime += dt;

            Vector3 start = handCenter;
            Vector3 end = _lastEnd;
            if (_target != null && !_target.IsDestroyed && _target.Samples.Length > 0)
                end = V.Add(NpcRegistry.Center(_target), _targetOffset);

            _lastStart = start;
            _lastEnd = end;

            float reach = 1f;
            float strength = 1f;

            switch (_phase)
            {
                case Phase.Travel:
                    reach = MathF.Min(1f, _phaseTime / _travelTime);
                    reach = 1f - (1f - reach) * (1f - reach); // ease-out
                    if (_phaseTime >= _travelTime)
                    {
                        _phase = Phase.Hold;
                        _phaseTime = 0f;
                    }
                    break;

                case Phase.Hold:
                    if (_phaseTime >= HoldTime)
                    {
                        _phase = Phase.Fade;
                        _phaseTime = 0f;
                    }
                    break;

                case Phase.Fade:
                    strength = 1f - _phaseTime / FadeTime;
                    if (strength <= 0f)
                    {
                        Stop();
                        return;
                    }
                    break;
            }

            Vector3 tip = V.Lerp(start, end, reach);

            // Re-shape the bolt ~35 times a second; in between it only follows the endpoints.
            if (_phaseTime >= _nextJitter || _phase == Phase.Travel)
            {
                _nextJitter = _phaseTime + rng.Range(0.02f, 0.04f);
                float length = V.Distance(start, tip);
                float roughness = length > 0.01f ? MathF.Min(0.22f, 0.9f / (length + 3f)) + 0.04f : 0f;
                Lightning.Bolt(_core.Points, MainPoints, start, tip, roughness, rng);

                Array.Copy(_core.Points, _glow.Points, MainPoints);
                Lightning.CopyOffset(_core.Points, _ghost.Points, MainPoints, V.Mul(viewRight, rng.Range(-0.03f, 0.03f)));

                _core.Commit(MainPoints);
                _glow.Commit(MainPoints);
                _ghost.Commit(MainPoints);

                BuildBranches(start, tip, rng);
            }

            float flicker = rng.Range(0.75f, 1f);
            _core.SetWidth(0.03f * strength * flicker, 0.014f * strength);
            _core.SetAlpha(MathF.Min(1f, strength * 1.2f));
            _glow.SetWidth(0.14f * strength * flicker, 0.07f * strength);
            _glow.SetAlpha(0.7f * strength);
            _ghost.SetWidth(0.02f * strength, 0.01f * strength);
            _ghost.SetAlpha(0.75f * strength);

            _core.SetVisible(true);
            _glow.SetVisible(true);
            _ghost.SetVisible(rng.Chance(0.5f));

            for (int i = 0; i < _branches.Length; i++)
            {
                _branches[i].SetWidth(0.012f * strength * flicker, 0.002f);
                _branches[i].SetAlpha(strength);
            }

            _light.transform.position = tip;
            _light.intensity = (_phase == Phase.Travel ? 5f : 7f * strength) * flicker;
            _light.range = 3f + 2f * strength;
            if (!_light.enabled)
                _light.enabled = true;
        }

        private void BuildBranches(Vector3 start, Vector3 tip, Rng rng)
        {
            Vector3 dir = V.Sub(tip, start);
            float length = V.Length(dir);

            for (int i = 0; i < _branches.Length; i++)
            {
                FxLine branch = _branches[i];
                if (length < 0.4f || rng.Chance(0.25f))
                {
                    branch.SetVisible(false);
                    continue;
                }

                int from = rng.Range(MainPoints / 5, MainPoints - 4);
                Vector3 origin = _core.Points[from];
                Vector3 branchDir = rng.InCone(dir, 55f);
                float branchLength = MathF.Min(2.5f, length * rng.Range(0.08f, 0.22f));
                Vector3 end = V.Add(origin, branchDir, branchLength);

                Lightning.Bolt(branch.Points, BranchPoints, origin, end, 0.3f, rng);
                branch.Commit(BranchPoints);
                branch.SetVisible(true);
            }
        }

        public void Stop()
        {
            _phase = Phase.Idle;
            _target = null;
            HideAll();
        }

        public void HideAll()
        {
            if (_generation != FxRoot.Generation)
                return; // objects already destroyed with the level

            _core?.SetVisible(false);
            _glow?.SetVisible(false);
            _ghost?.SetVisible(false);
            foreach (var b in _branches)
                b.SetVisible(false);
            if (_light != null && _light.enabled)
                _light.enabled = false;
        }
    }
}
