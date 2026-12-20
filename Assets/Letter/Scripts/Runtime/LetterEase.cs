using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Mektup animasyonlarında kullanılan yumuşatma fonksiyonları.</summary>
    public static class LetterEase
    {
        public static float Clamp01(float t) => t < 0f ? 0f : (t > 1f ? 1f : t);
        public static float InOutSine(float t) { t = Clamp01(t); return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f; }
        public static float OutCubic(float t) { t = Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
        public static float InCubic(float t) { t = Clamp01(t); return t * t * t; }
        public static float InOutCubic(float t) { t = Clamp01(t); return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f; }
        public static float OutQuint(float t) { t = Clamp01(t); float u = 1f - t; return 1f - u * u * u * u * u; }
        public static float Smooth(float a, float b, float x) { if (a == b) return x < a ? 0f : 1f; float t = Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        /// <summary>0..1 aralığında, [start,end] penceresine göre normalize edilmiş zaman.</summary>
        public static float Window(float t, float start, float end) => Clamp01((t - start) / Mathf.Max(1e-5f, end - start));

        /// <summary>Tamsayı tohumdan deterministik 0..1 değer.</summary>
        public static float Hash(int a, int b = 0, int c = 0)
        {
            unchecked
            {
                uint h = (uint)a * 0x8da6b343u ^ (uint)b * 0xd8163841u ^ (uint)c * 0xcb1ab31fu;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
