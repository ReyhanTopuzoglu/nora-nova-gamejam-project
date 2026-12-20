using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Yumuşatma ve deterministik rastgelelik yardımcıları.</summary>
    public static class BirdEase
    {
        public static float C01(float t) => t < 0f ? 0f : (t > 1f ? 1f : t);
        public static float Smooth(float t) { t = C01(t); return t * t * (3f - 2f * t); }
        public static float Smoother(float t) { t = C01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
        public static float OutCubic(float t) { t = C01(t); float u = 1f - t; return 1f - u * u * u; }
        public static float InCubic(float t) { t = C01(t); return t * t * t; }
        public static float InOutSine(float t) { t = C01(t); return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f; }
        public static float Win(float t, float a, float b) => C01((t - a) / Mathf.Max(1e-5f, b - a));
        /// <summary>Çan eğrisi: a'da 0, ortada 1, b'de 0.</summary>
        public static float Bump(float t, float a, float b) { float x = Win(t, a, b); return Mathf.Sin(x * Mathf.PI); }
        /// <summary>Sönümlü yay tepkisi: t anındaki itkiden sonra salınım (t<0: 0).</summary>
        public static float Ring(float t, float freq, float damp) => t < 0f ? 0f : Mathf.Sin(t * freq * 6.2832f) * Mathf.Exp(-t * damp);
        public static float Hash(int a, int b = 0)
        {
            unchecked
            {
                uint h = (uint)a * 0x8da6b343u ^ (uint)b * 0xd8163841u ^ 0x9e3779b9u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
        public static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
