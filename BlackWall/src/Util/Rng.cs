using System;

using UnityEngine;

namespace BlackWall.Util
{
    /// <summary>Small allocation-free xorshift RNG (UnityEngine.Random would be an IL2CPP call per number).</summary>
    internal sealed class Rng
    {
        private uint _state;

        public Rng(uint seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public static readonly Rng Shared = new Rng((uint)Environment.TickCount);

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>[0, 1)</summary>
        public float Next01() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>[-1, 1)</summary>
        public float NextSigned() => Next01() * 2f - 1f;

        public float Range(float min, float max) => min + (max - min) * Next01();

        public int Range(int minInclusive, int maxExclusive) => maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));

        public bool Chance(float probability) => Next01() < probability;

        public Vector3 OnUnitSphere()
        {
            // Marsaglia
            float x1, x2, s;
            do
            {
                x1 = NextSigned();
                x2 = NextSigned();
                s = x1 * x1 + x2 * x2;
            }
            while (s >= 1f || s < 1e-6f);

            float f = 2f * MathF.Sqrt(1f - s);
            return V.Make(x1 * f, x2 * f, 1f - 2f * s);
        }

        /// <summary>A random unit vector within <paramref name="spreadDeg"/> degrees of <paramref name="dir"/>.</summary>
        public Vector3 InCone(Vector3 dir, float spreadDeg)
        {
            V.Basis(dir, out Vector3 u, out Vector3 w);
            float angle = Range(0f, spreadDeg) * (MathF.PI / 180f);
            float phi = Range(0f, MathF.PI * 2f);
            float sin = MathF.Sin(angle);
            Vector3 n = V.Normalize(dir);
            Vector3 v = V.Add(V.Mul(n, MathF.Cos(angle)), V.Add(V.Mul(u, MathF.Cos(phi) * sin), V.Mul(w, MathF.Sin(phi) * sin)));
            return v;
        }
    }
}
