using System;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// Lock-on marker on the NPC the hand is pointing at: a rotating diamond and a counter-rotating triangle that face
    /// the player, plus a thin crackling tether. Pulses harder once the first trigger tap is in.
    /// </summary>
    internal sealed class TargetMarker
    {
        private const int TetherPoints = 17;

        private FxLine _diamond;
        private FxLine _triangle;
        private FxLine _tether;
        private int _generation = -1;
        private float _spin;
        private float _nextTether;

        public void Build()
        {
            if (_generation == FxRoot.Generation)
                return;

            _generation = FxRoot.Generation;

            _diamond = new FxLine("Target Diamond", FxMat.Core, 4);
            _diamond.SetLoop(true);
            _triangle = new FxLine("Target Triangle", FxMat.Glow, 3);
            _triangle.SetLoop(true);
            _tether = new FxLine("Target Tether", FxMat.Glow, TetherPoints);
        }

        public void Show(Vector3 target, Vector3 viewer, Vector3 handCenter, float distance, bool charged, float dt, Rng rng)
        {
            _spin += dt * (charged ? 5f : 1.6f);

            Vector3 viewDir = V.Normalize(V.Sub(target, viewer));
            V.Basis(viewDir, out Vector3 u, out Vector3 w);

            // Keep the marker a similar size on screen, within reason.
            float size = Math.Clamp(0.12f + distance * 0.03f, 0.2f, 0.9f);
            float pulse = 1f + (charged ? 0.25f : 0.08f) * MathF.Sin(_spin * 4f);

            for (int i = 0; i < 4; i++)
            {
                float a = _spin + i * MathF.PI * 0.5f;
                _diamond.Points[i] = V.Add(target, V.Add(V.Mul(u, MathF.Cos(a) * size * pulse), V.Mul(w, MathF.Sin(a) * size * pulse)));
            }

            for (int i = 0; i < 3; i++)
            {
                float a = -_spin * 1.3f + i * MathF.PI * 2f / 3f;
                float r = size * 0.65f;
                _triangle.Points[i] = V.Add(target, V.Add(V.Mul(u, MathF.Cos(a) * r), V.Mul(w, MathF.Sin(a) * r)));
            }

            _diamond.Commit(4);
            _triangle.Commit(3);

            float width = Math.Clamp(0.006f + distance * 0.0012f, 0.006f, 0.04f) * (charged ? 1.6f : 1f);
            _diamond.SetWidth(width);
            _triangle.SetWidth(width * 1.6f);
            _diamond.SetAlpha(charged ? 1f : 0.75f);
            _triangle.SetAlpha(charged ? 0.9f : 0.45f);
            _diamond.SetVisible(true);
            _triangle.SetVisible(true);

            // Faint crackling tether from the hand, only when armed with a tap.
            if (charged)
            {
                _nextTether -= dt;
                if (_nextTether <= 0f)
                {
                    _nextTether = rng.Range(0.03f, 0.06f);
                    Lightning.Bolt(_tether.Points, TetherPoints, handCenter, target, 0.06f, rng);
                    _tether.Commit(TetherPoints);
                }

                _tether.SetWidth(0.004f, 0.002f);
                _tether.SetAlpha(0.35f);
                _tether.SetVisible(rng.Chance(0.7f));
            }
            else
            {
                _tether.SetVisible(false);
            }
        }

        public void Hide()
        {
            if (_generation != FxRoot.Generation)
                return;

            _diamond?.SetVisible(false);
            _triangle?.SetVisible(false);
            _tether?.SetVisible(false);
        }
    }
}
