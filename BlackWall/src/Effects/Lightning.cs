using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>Procedural lightning: fractal midpoint displacement between two points.</summary>
    internal static class Lightning
    {
        /// <summary>
        /// Fills <paramref name="pts"/>[0..count) with a bolt from <paramref name="a"/> to <paramref name="b"/>.
        /// <paramref name="count"/> must be 2^n + 1 (5, 9, 17, 33). <paramref name="roughness"/> is the first
        /// displacement as a fraction of the bolt length; it halves at every subdivision, which gives the fractal look.
        /// </summary>
        public static void Bolt(Vector3[] pts, int count, Vector3 a, Vector3 b, float roughness, Rng rng)
        {
            pts[0] = a;
            pts[count - 1] = b;

            Vector3 d = V.Sub(b, a);
            float length = V.Length(d);
            V.Basis(d, out Vector3 u, out Vector3 w);

            float amplitude = length * roughness;

            for (int step = count - 1; step > 1; step /= 2)
            {
                int half = step / 2;
                for (int i = half; i < count - 1; i += step)
                {
                    Vector3 mid = V.Lerp(pts[i - half], pts[i + half], 0.5f);
                    float ox = rng.NextSigned() * amplitude;
                    float oy = rng.NextSigned() * amplitude;
                    pts[i] = V.Add(mid, V.Add(V.Mul(u, ox), V.Mul(w, oy)));
                }

                amplitude *= 0.5f;
            }
        }

        /// <summary>Copies <paramref name="src"/> into <paramref name="dst"/> shifted by <paramref name="offset"/> (chromatic "ghost" copies).</summary>
        public static void CopyOffset(Vector3[] src, Vector3[] dst, int count, Vector3 offset)
        {
            for (int i = 0; i < count; i++)
                dst[i] = V.Add(src[i], offset);
        }

        /// <summary>Fills a circle of <paramref name="count"/> points around <paramref name="center"/> in the plane perpendicular to <paramref name="normal"/>.</summary>
        public static void Ring(Vector3[] pts, int count, Vector3 center, Vector3 normal, float radius, float wobble, float phase, Rng rng)
        {
            V.Basis(normal, out Vector3 u, out Vector3 w);
            float stepRad = 2f * System.MathF.PI / count;

            for (int i = 0; i < count; i++)
            {
                float angle = phase + i * stepRad;
                float r = radius * (1f + (wobble > 0f ? rng.NextSigned() * wobble : 0f));
                pts[i] = V.Add(center, V.Add(V.Mul(u, System.MathF.Cos(angle) * r), V.Mul(w, System.MathF.Sin(angle) * r)));
            }
        }
    }
}
