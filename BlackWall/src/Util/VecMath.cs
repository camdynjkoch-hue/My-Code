using System;

using UnityEngine;

namespace BlackWall.Util
{
    /// <summary>
    /// Vector math done in managed code on <see cref="Vector3"/>'s fields.
    /// Under Il2CppInterop every Vector3 operator/method is a call into the IL2CPP runtime, which adds up fast when
    /// building lightning bolts every frame. Plain field math is free and keeps the effects cheap.
    /// </summary>
    internal static class V
    {
        public static readonly Vector3 Zero = Make(0f, 0f, 0f);
        public static readonly Vector3 Up = Make(0f, 1f, 0f);
        public static readonly Vector3 Forward = Make(0f, 0f, 1f);

        public static Vector3 Make(float x, float y, float z)
        {
            Vector3 v = default;
            v.x = x;
            v.y = y;
            v.z = z;
            return v;
        }

        public static Vector3 Add(Vector3 a, Vector3 b) => Make(a.x + b.x, a.y + b.y, a.z + b.z);

        public static Vector3 Add(Vector3 a, Vector3 b, float bScale) => Make(a.x + b.x * bScale, a.y + b.y * bScale, a.z + b.z * bScale);

        public static Vector3 Sub(Vector3 a, Vector3 b) => Make(a.x - b.x, a.y - b.y, a.z - b.z);

        public static Vector3 Mul(Vector3 a, float s) => Make(a.x * s, a.y * s, a.z * s);

        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        public static Vector3 Cross(Vector3 a, Vector3 b) => Make(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

        public static float SqrLength(Vector3 a) => a.x * a.x + a.y * a.y + a.z * a.z;

        public static float Length(Vector3 a) => MathF.Sqrt(SqrLength(a));

        public static float Distance(Vector3 a, Vector3 b) => Length(Sub(a, b));

        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => Make(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);

        public static Vector3 Normalize(Vector3 a, Vector3 fallback)
        {
            float len = Length(a);
            return len > 1e-6f ? Mul(a, 1f / len) : fallback;
        }

        public static Vector3 Normalize(Vector3 a) => Normalize(a, Forward);

        /// <summary>Angle between two directions, in degrees.</summary>
        public static float AngleDeg(Vector3 a, Vector3 b)
        {
            float denom = MathF.Sqrt(SqrLength(a) * SqrLength(b));
            if (denom < 1e-9f)
                return 180f;

            float cos = Math.Clamp(Dot(a, b) / denom, -1f, 1f);
            return MathF.Acos(cos) * (180f / MathF.PI);
        }

        /// <summary>Two unit vectors perpendicular to <paramref name="dir"/> and to each other.</summary>
        public static void Basis(Vector3 dir, out Vector3 u, out Vector3 w)
        {
            Vector3 n = Normalize(dir);
            Vector3 helper = MathF.Abs(n.y) < 0.95f ? Up : Make(1f, 0f, 0f);
            u = Normalize(Cross(n, helper));
            w = Cross(n, u);
        }

        /// <summary>Rotates <paramref name="v"/> by <paramref name="degrees"/> around the unit axis <paramref name="axis"/> (Rodrigues).</summary>
        public static Vector3 RotateAround(Vector3 v, Vector3 axis, float degrees)
        {
            float rad = degrees * (MathF.PI / 180f);
            float c = MathF.Cos(rad);
            float s = MathF.Sin(rad);
            Vector3 k = Normalize(axis);
            Vector3 term1 = Mul(v, c);
            Vector3 term2 = Mul(Cross(k, v), s);
            Vector3 term3 = Mul(k, Dot(k, v) * (1f - c));
            return Add(Add(term1, term2), term3);
        }
    }

    internal static class Col
    {
        public static Color Make(float r, float g, float b, float a = 1f)
        {
            Color c = default;
            c.r = r;
            c.g = g;
            c.b = b;
            c.a = a;
            return c;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Scale(Color c, float s) => Make(c.r * s, c.g * s, c.b * s, c.a);
    }
}
