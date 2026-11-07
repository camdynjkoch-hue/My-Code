using System;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// The red lightning that crawls around the right hand while BlackWall is armed: surface arcs, tendrils reaching
    /// outward, a forward arc along the aim, a dark chromatic "ghost" of one arc, sparks, glitch bars and a flickering
    /// red point light. Also shows a faint hint when the hand is at the temple while disarmed.
    /// </summary>
    internal sealed class HandAura
    {
        private const int ArcPoints = 9;

        private struct ArcState
        {
            public float NextRefresh;
            public bool Lit;
        }

        private FxLine[] _arcs = Array.Empty<FxLine>();
        private ArcState[] _arcState = Array.Empty<ArcState>();
        private FxLine _ghost;
        private Light _light;
        private int _generation = -1;
        private int _arcCount;

        private float _power;
        private float _targetPower;
        private float _burst;
        private float _charge;
        private float _sparkDebt;
        private float _glitchDebt;

        public bool Armed { get; private set; }

        public void Build(int arcCount)
        {
            if (_generation == FxRoot.Generation && _arcCount == arcCount)
                return;

            _generation = FxRoot.Generation;
            _arcCount = arcCount;

            _arcs = new FxLine[arcCount];
            _arcState = new ArcState[arcCount];
            for (int i = 0; i < arcCount; i++)
                _arcs[i] = new FxLine("Hand Arc", FxMat.Core, ArcPoints);

            _ghost = new FxLine("Hand Ghost", FxMat.Blood, ArcPoints);
            _light = FxRoot.CreateLight("Hand Light", 1.4f);
        }

        public void SetArmed(bool armed)
        {
            Armed = armed;
            _targetPower = armed ? 1f : 0f;
        }

        /// <summary>Faint arcs while the disarmed hand is at the temple, so the player knows the gesture is lined up.</summary>
        public void SetHint(bool hint)
        {
            if (!Armed)
                _targetPower = hint ? 0.18f : 0f;
        }

        public void Burst(float amount) => _burst = MathF.Max(_burst, amount);

        /// <summary>First trigger tap registered: brighten until the second tap or the window closes.</summary>
        public void Charge() => _charge = 1f;

        public void Update(float dt, Vector3 center, Vector3 aim, Vector3 viewRight, float now, Rng rng, SparkSystem sparks, GlitchSystem glitch, int quality)
        {
            float rate = _targetPower > _power ? 4f : 3f;
            _power = MoveTowards(_power, _targetPower, rate * dt);
            _burst = MathF.Max(0f, _burst - dt * 2.2f);
            _charge = MathF.Max(0f, _charge - dt * 2.5f);

            float intensity = MathF.Min(1.6f, _power + _burst * 0.8f + _charge * 0.35f);

            if (intensity <= 0.01f)
            {
                HideAll();
                return;
            }

            // Arcs.
            int lit = Math.Max(1, (int)MathF.Ceiling(_arcs.Length * MathF.Min(1f, intensity)));
            for (int i = 0; i < _arcs.Length; i++)
            {
                FxLine arc = _arcs[i];
                ref ArcState state = ref _arcState[i];

                if (i >= lit)
                {
                    arc.SetVisible(false);
                    continue;
                }

                if (now >= state.NextRefresh)
                {
                    state.NextRefresh = now + rng.Range(0.03f, 0.075f);
                    state.Lit = rng.Chance(0.88f);
                    BuildArc(i, arc, center, aim, intensity, rng);
                }

                arc.SetVisible(state.Lit);
            }

            // Chromatic ghost: a dark copy of arc 0, shifted sideways, flickering.
            if (_arcs.Length > 0 && rng.Chance(0.45f * MathF.Min(1f, intensity)))
            {
                Lightning.CopyOffset(_arcs[0].Points, _ghost.Points, ArcPoints, V.Mul(viewRight, rng.Range(0.006f, 0.016f)));
                _ghost.Commit(ArcPoints);
                _ghost.SetWidth(0.012f * intensity, 0.004f * intensity);
                _ghost.SetAlpha(0.8f);
                _ghost.SetVisible(true);
            }
            else
            {
                _ghost.SetVisible(false);
            }

            // Sparks.
            float sparkRate = (quality == 0 ? 10f : quality == 1 ? 22f : 36f) * intensity;
            _sparkDebt += sparkRate * dt;
            int sparkCount = (int)_sparkDebt;
            if (sparkCount > 0)
            {
                _sparkDebt -= sparkCount;
                sparks.Emit(center, aim, 180f, 0.25f, 1.1f + _burst, 0.1f, 0.3f, 0.0035f, sparkCount, rng);
            }

            // Glitch bars around the hand.
            float glitchRate = (quality == 0 ? 3f : 7f) * MathF.Min(1f, intensity) + _burst * 20f;
            _glitchDebt += glitchRate * dt;
            while (_glitchDebt >= 1f)
            {
                _glitchDebt -= 1f;
                Vector3 p = V.Add(center, rng.OnUnitSphere(), rng.Range(0.03f, 0.16f));
                GlitchSystem.Kind kind = rng.Chance(0.55f) ? GlitchSystem.Kind.Dark : rng.Chance(0.7f) ? GlitchSystem.Kind.Red : GlitchSystem.Kind.Hot;
                glitch.Spawn(kind, p, viewRight, rng.Range(0.03f, 0.1f), rng.Range(0.004f, 0.014f), rng.Range(0.03f, 0.1f), 0.012f);
            }

            // Light.
            float flicker = rng.Range(0.55f, 1f);
            _light.transform.position = center;
            _light.intensity = (1.4f * flicker * MathF.Min(1f, intensity)) + _burst * 5f;
            _light.range = 1.3f + _burst * 2.5f;
            if (!_light.enabled)
                _light.enabled = true;
        }

        private void BuildArc(int index, FxLine arc, Vector3 center, Vector3 aim, float intensity, Rng rng)
        {
            Vector3 a, b;
            float roughness;

            switch (index % 3)
            {
                case 0: // surface arc hugging the hand
                    a = V.Add(center, rng.OnUnitSphere(), rng.Range(0.035f, 0.065f));
                    b = V.Add(center, rng.OnUnitSphere(), rng.Range(0.05f, 0.09f));
                    roughness = 0.35f;
                    break;
                case 1: // tendril reaching outward
                    a = V.Add(center, rng.OnUnitSphere(), 0.02f);
                    b = V.Add(center, rng.OnUnitSphere(), rng.Range(0.1f, 0.2f) * (0.6f + 0.4f * MathF.Min(1f, intensity)));
                    roughness = 0.3f;
                    break;
                default: // forward arc along the fingers / aim
                    a = V.Add(center, rng.OnUnitSphere(), 0.025f);
                    b = V.Add(V.Add(center, aim, rng.Range(0.1f, 0.22f)), rng.OnUnitSphere(), 0.04f);
                    roughness = 0.25f;
                    break;
            }

            Lightning.Bolt(arc.Points, ArcPoints, a, b, roughness, rng);
            arc.Commit(ArcPoints);

            float w = rng.Range(0.004f, 0.009f) * MathF.Min(1.3f, 0.5f + intensity * 0.6f);
            arc.SetWidth(w, w * 0.35f);
            float alpha = MathF.Min(1f, 0.35f + intensity * 0.65f);
            arc.SetColor(Col.Make(1f, 1f, 1f, alpha), Col.Make(1f, 0.6f, 0.6f, alpha * 0.6f));
        }

        public void HideAll()
        {
            if (_generation != FxRoot.Generation)
                return; // objects already destroyed with the level

            foreach (var arc in _arcs)
                arc.SetVisible(false);

            _ghost?.SetVisible(false);

            if (_light != null && _light.enabled)
                _light.enabled = false;
        }

        public void ResetState()
        {
            _power = 0f;
            _targetPower = 0f;
            _burst = 0f;
            _charge = 0f;
            Armed = false;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta)
                return target;

            return current + MathF.Sign(target - current) * maxDelta;
        }
    }
}
