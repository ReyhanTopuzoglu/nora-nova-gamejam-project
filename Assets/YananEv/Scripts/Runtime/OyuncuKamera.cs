using UnityEngine;

namespace Nora.YananEv
{
    /// <summary>Kamera yuvasının altındaki kameraya hafif adım salınımı, basamak yumuşatması ve sarsıntı ekler.</summary>
    public class OyuncuKamera : MonoBehaviour
    {
        public OyuncuKontrol oyuncu;
        [Header("Adım salınımı")]
        public float dikeySalinim = 0.028f;
        public float yanSalinim = 0.016f;
        public float adimUzunlugu = 0.78f;
        [Header("Sarsıntı")]
        public float enFazlaKayma = 0.11f;
        public float enFazlaDonme = 3.2f;
        public float sonum = 1.5f;

        public event System.Action Adim;
        public float Sarsinti { get; private set; }

        float yol, agirlik, sonY, yKayma; int sonAdim; bool hazir;

        /// <summary>0..1 arası sarsıntı ekler; kendiliğinden söner.</summary>
        public void Sars(float guc) => Sarsinti = Mathf.Clamp01(Mathf.Max(Sarsinti, guc));

        void LateUpdate()
        {
            float dt = Time.deltaTime; float h = oyuncu.Yerde ? oyuncu.YatayHiz : 0f;
            agirlik = Mathf.MoveTowards(agirlik, Mathf.Clamp01(h / oyuncu.yurume), dt * 5f);
            yol += h * dt / (oyuncu.Kosuyor ? adimUzunlugu * 1.45f : adimUzunlugu);
            int a = Mathf.FloorToInt(yol); if (a != sonAdim) { sonAdim = a; if (h > 0.6f) Adim?.Invoke(); }

            // Basamak çıkarken gövde sıçrasa da göz yüksekliği yumuşak izler
            float y = oyuncu.transform.position.y; if (!hazir || Mathf.Abs(y - sonY) > 0.6f) { hazir = true; yKayma = 0f; } else yKayma -= y - sonY;
            sonY = y; yKayma = Mathf.Clamp(Mathf.Lerp(yKayma, 0f, 1f - Mathf.Exp(-14f * dt)), -0.3f, 0.3f);

            float p = yol * Mathf.PI; float g = agirlik * (oyuncu.Kosuyor ? 1.5f : 1f);
            var konum = new Vector3(Mathf.Cos(p) * yanSalinim * g, -Mathf.Abs(Mathf.Sin(p)) * dikeySalinim * g + yKayma, 0f);
            Vector3 don = new Vector3(0f, 0f, Mathf.Cos(p) * 0.22f * g);

            if (Sarsinti > 0f)
            {
                float s = Sarsinti * Sarsinti, t = Time.time * 23f;
                konum += new Vector3(N(1.3f, t), N(5.7f, t), 0f) * (enFazlaKayma * s);
                don += new Vector3(N(9.1f, t), N(13.9f, t), N(17.3f, t)) * (enFazlaDonme * s);
                Sarsinti = Mathf.Max(0f, Sarsinti - sonum * dt * Mathf.Lerp(0.35f, 1f, Sarsinti));
            }
            transform.localPosition = konum; transform.localRotation = Quaternion.Euler(don);
        }
        static float N(float a, float t) => Mathf.PerlinNoise(a, t) * 2f - 1f;
    }
}
