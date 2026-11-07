using System;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// Digital glitch / distortion bars: short flat slabs of black or blood-red that pop in for a few frames, skip
    /// sideways like corrupted scanlines, and vanish. Also used for the vertical "wall" slabs on impact.
    /// </summary>
    internal sealed class GlitchSystem
    {
        private struct Bar
        {
            public Vector3 Center;
            public Vector3 Axis;
            public float HalfLength;
            public float Width;
            public float Life;
            public float MaxLife;
            public float Skip;
            public bool Active;
        }

        private FxLine[] _darkLines = Array.Empty<FxLine>();
        private FxLine[] _redLines = Array.Empty<FxLine>();
        private FxLine[] _hotLines = Array.Empty<FxLine>();
        private Bar[] _dark = Array.Empty<Bar>();
        private Bar[] _red = Array.Empty<Bar>();
        private Bar[] _hot = Array.Empty<Bar>();
        private int _nextDark, _nextRed, _nextHot;
        private int _generation = -1;
        private int _capacity;

        public enum Kind { Dark, Red, Hot }

        public void Build(int capacityPerKind)
        {
            if (_generation == FxRoot.Generation && _capacity == capacityPerKind)
                return;

            _generation = FxRoot.Generation;
            _capacity = capacityPerKind;

            _darkLines = CreateLines(capacityPerKind, FxMat.Void);
            _redLines = CreateLines(capacityPerKind, FxMat.Blood);
            _hotLines = CreateLines(Math.Max(2, capacityPerKind / 2), FxMat.Core);
            _dark = new Bar[_darkLines.Length];
            _red = new Bar[_redLines.Length];
            _hot = new Bar[_hotLines.Length];
            _nextDark = _nextRed = _nextHot = 0;
        }

        private static FxLine[] CreateLines(int count, FxMat mat)
        {
            var lines = new FxLine[count];
            for (int i = 0; i < count; i++)
                lines[i] = new FxLine("Glitch", mat, 2);
            return lines;
        }

        /// <param name="axis">Direction the bar extends along (usually the camera's right vector for scanline-style bars).</param>
        /// <param name="skip">How far (m) the bar jumps sideways each frame.</param>
        public void Spawn(Kind kind, Vector3 center, Vector3 axis, float length, float width, float life, float skip)
        {
            Bar[] bars;
            int index;

            switch (kind)
            {
                case Kind.Dark:
                    bars = _dark;
                    index = _nextDark;
                    _nextDark = bars.Length == 0 ? 0 : (_nextDark + 1) % bars.Length;
                    break;
                case Kind.Red:
                    bars = _red;
                    index = _nextRed;
                    _nextRed = bars.Length == 0 ? 0 : (_nextRed + 1) % bars.Length;
                    break;
                default:
                    bars = _hot;
                    index = _nextHot;
                    _nextHot = bars.Length == 0 ? 0 : (_nextHot + 1) % bars.Length;
                    break;
            }

            if (bars.Length == 0)
                return;

            ref Bar b = ref bars[index];
            b.Center = center;
            b.Axis = V.Normalize(axis);
            b.HalfLength = length * 0.5f;
            b.Width = width;
            b.Life = life;
            b.MaxLife = life;
            b.Skip = skip;
            b.Active = true;
        }

        public void Update(float dt, Rng rng)
        {
            UpdateKind(_dark, _darkLines, dt, rng, 0.9f);
            UpdateKind(_red, _redLines, dt, rng, 0.85f);
            UpdateKind(_hot, _hotLines, dt, rng, 1f);
        }

        private static void UpdateKind(Bar[] bars, FxLine[] lines, float dt, Rng rng, float alpha)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                ref Bar b = ref bars[i];
                FxLine line = lines[i];

                if (!b.Active)
                {
                    line.SetVisible(false);
                    continue;
                }

                b.Life -= dt;
                if (b.Life <= 0f)
                {
                    b.Active = false;
                    line.SetVisible(false);
                    continue;
                }

                // Skip sideways like a corrupted scanline; occasionally drop a frame.
                if (rng.Chance(0.15f))
                {
                    line.SetVisible(false);
                    continue;
                }

                Vector3 center = V.Add(b.Center, b.Axis, rng.NextSigned() * b.Skip);
                float half = b.HalfLength * rng.Range(0.7f, 1.1f);
                line.Points[0] = V.Add(center, b.Axis, -half);
                line.Points[1] = V.Add(center, b.Axis, half);
                line.Commit(2);
                line.SetWidth(b.Width);
                line.SetAlpha(alpha);
                line.SetVisible(true);
            }
        }

        public void HideAll()
        {
            if (_generation != FxRoot.Generation)
                return;

            Hide(_dark, _darkLines);
            Hide(_red, _redLines);
            Hide(_hot, _hotLines);
        }

        private static void Hide(Bar[] bars, FxLine[] lines)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i].Active = false;
                lines[i].SetVisible(false);
            }
        }
    }
}
