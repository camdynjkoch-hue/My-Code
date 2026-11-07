using System;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// Glowing red electrical particles: short streaks that fly out, jitter like charged particles, and burn out.
    /// A fixed pool of 2-point lines, simulated in managed code. Oldest sparks are recycled when the pool is full.
    /// </summary>
    internal sealed class SparkSystem
    {
        private struct Spark
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
            public float Width;
            public bool Active;
        }

        private const float Drag = 3.5f;
        private const float Jitter = 6f;
        private const float StreakTime = 0.03f;

        private FxLine[] _lines = Array.Empty<FxLine>();
        private Spark[] _sparks = Array.Empty<Spark>();
        private int _next;
        private int _generation = -1;
        private int _capacity;

        public void Build(int capacity)
        {
            if (_generation == FxRoot.Generation && _capacity == capacity)
                return;

            _generation = FxRoot.Generation;
            _capacity = capacity;
            _lines = new FxLine[capacity];
            _sparks = new Spark[capacity];
            _next = 0;

            for (int i = 0; i < capacity; i++)
            {
                _lines[i] = new FxLine("Spark", FxMat.Ember, 2);
            }
        }

        public void Emit(Vector3 position, Vector3 direction, float spreadDeg, float speedMin, float speedMax, float lifeMin, float lifeMax, float width, int count, Rng rng)
        {
            if (_sparks.Length == 0)
                return;

            for (int n = 0; n < count; n++)
            {
                ref Spark s = ref _sparks[_next];
                _next = (_next + 1) % _sparks.Length;

                Vector3 dir = spreadDeg >= 180f ? rng.OnUnitSphere() : rng.InCone(direction, spreadDeg);
                s.Position = position;
                s.Velocity = V.Mul(dir, rng.Range(speedMin, speedMax));
                s.MaxLife = rng.Range(lifeMin, lifeMax);
                s.Life = s.MaxLife;
                s.Width = width * rng.Range(0.6f, 1.3f);
                s.Active = true;
            }
        }

        public void Update(float dt, Rng rng)
        {
            float drag = MathF.Max(0f, 1f - Drag * dt);

            for (int i = 0; i < _sparks.Length; i++)
            {
                ref Spark s = ref _sparks[i];
                FxLine line = _lines[i];

                if (!s.Active)
                {
                    line.SetVisible(false);
                    continue;
                }

                s.Life -= dt;
                if (s.Life <= 0f)
                {
                    s.Active = false;
                    line.SetVisible(false);
                    continue;
                }

                // Electric wobble + drag.
                s.Velocity = V.Mul(V.Add(s.Velocity, V.Mul(rng.OnUnitSphere(), Jitter * dt)), drag);
                s.Position = V.Add(s.Position, s.Velocity, dt);

                float t = s.Life / s.MaxLife;
                line.Points[0] = s.Position;
                line.Points[1] = V.Sub(s.Position, V.Mul(s.Velocity, StreakTime));
                line.Commit(2);
                line.SetWidth(s.Width * t, 0f);
                line.SetColor(Col.Make(1f, 0.85f + 0.15f * t, 0.85f, t), Col.Make(1f, 0.4f, 0.4f, 0f));
                line.SetVisible(true);
            }
        }

        public void HideAll()
        {
            if (_generation != FxRoot.Generation)
                return;

            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].Active = false;
                _lines[i].SetVisible(false);
            }
        }
    }
}
