using System.Collections.Generic;
using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Baloncukların süzülmesi. Görseldeki baloncuklar kendi yerlerinden yavaşça yukarı süzülür, hafifçe sağa sola salınır;
    /// büyükler yavaş, küçükler daha hızlı yükselir. Üstten çıkan baloncuk görünmeden alttan yeniden girer (kesintisiz döngü).
    /// Yeniden girişler çeşmenin iki yanındaki şeritlerden olur; baloncuklar çeşmenin önünden geçmez.
    /// Su ve yazı animasyonlarından bağımsızdır: bu bileşeni kapatmak yalnızca baloncukları durdurur.
    /// </summary>
    public class NovaBubbleField : MonoBehaviour
    {
        [Header("Hız")]
        [Tooltip("Genel yükselme hızı çarpanı.")] public float speedScale = 1f;
        [Tooltip("Yükselme hızı (piksel/sn) = taban + boyutKatsayısı / karekök(yarıçap).")] public float baseSpeed = 10f;
        public float sizeSpeed = 120f;

        [Header("Salınım")]
        [Tooltip("Sağa sola kayma genliği aralığı (piksel).")] public Vector2 driftAmplitude = new Vector2(6f, 20f);
        [Tooltip("Salınım periyodu aralığı (saniye).")] public Vector2 driftPeriod = new Vector2(16f, 34f);
        [Tooltip("Çok hafif nefes alma (ölçek) oranı.")] public float breath = 0.012f;

        [Header("Geçiş")]
        [Tooltip("Görseldeki baloncuğun birebir halinden süzülme görünümüne geçiş süresi (sn).")] public float crossfade = 3.5f;
        [Tooltip("Sonradan eklenen baloncukların ilk açılışta belirme süresi (sn).")] public float fadeInTime = 3f;

        [Header("Yerleşim (görsel pikseli)")]
        [Tooltip("Baloncukların hiç giremeyeceği çeşme bölgesi: x aralığı.")] public Vector2 fountainX = new Vector2(440f, 1085f);
        [Tooltip("Çeşme bölgesinin y aralığı (üst sivri uçtan basamaklara).")] public Vector2 fountainY = new Vector2(225f, 1270f);
        [Tooltip("Yeniden giriş şeritleri: görselin solundan ve sağından taşan alan dahil (16:9 yan dolgu).")]
        public Vector2 leftLane = new Vector2(-430f, 440f), rightLane = new Vector2(1085f, 1966f);
        public int seed = 11;

        public readonly List<NovaBubble> bubbles = new List<NovaBubble>();
        System.Random rng;
        bool started;

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Start() { Init(); }

        public void Init()
        {
            rng = new System.Random(seed);
            bubbles.Clear();
            GetComponentsInChildren(true, bubbles);
            foreach (var b in bubbles)
            {
                b.speed = Speed(b.radiusPx);
                b.driftAmp = R(driftAmplitude.x, driftAmplitude.y);
                // görsel kenarında kesilmiş baloncuklar kenarda kalsın: yatay salınımı çok küçük
                if (b.fromIllustration && (b.originPx.x - b.radiusPx < 0 || b.originPx.x + b.radiusPx > NovaImage.Width)) b.driftAmp = 2f;
                b.driftFreq = 2f * Mathf.PI / R(driftPeriod.x, driftPeriod.y);
                b.driftPhase = R(0f, 2f * Mathf.PI);
                b.breathFreq = R(0.25f, 0.5f) * 2f * Mathf.PI;
                b.age = 0f;
                b.baseX = b.originPx.x - b.driftAmp * Mathf.Sin(b.driftPhase); // t=0'da tam görseldeki yerinde
                b.y = b.originPx.y;
                b.respawned = false;
                b.fadeIn = b.fromIllustration ? 1f : 0f;
                Apply(b);
            }
            started = true;
        }

        float Speed(float r) => (baseSpeed + sizeSpeed / Mathf.Sqrt(Mathf.Max(4f, r))) * R(0.9f, 1.1f);

        void Update()
        {
            if (!started) Init();
            float dt = Time.deltaTime;
            foreach (var b in bubbles)
            {
                b.age += dt;
                b.y -= b.speed * speedScale * dt;
                if (!b.fromIllustration && !b.respawned) b.fadeIn = Mathf.Clamp01(b.fadeIn + dt / Mathf.Max(0.01f, fadeInTime));
                if (b.y + b.radiusPx * 1.15f < -8f) Respawn(b);   // tamamen kadraj üstünde: görünmeden yeniden doğar
                Apply(b);
            }
        }

        void Respawn(NovaBubble b)
        {
            float r = b.radiusPx;
            b.driftAmp = R(driftAmplitude.x, driftAmplitude.y);
            float pad = r * 1.1f + b.driftAmp + 6f;
            // çeşmeye değmeyen şeritlerden biri (genişliğe göre seçilir)
            float l0 = leftLane.x + pad, l1 = Mathf.Min(leftLane.y, fountainX.x) - pad;
            float r0 = Mathf.Max(rightLane.x, fountainX.y) + pad, r1 = rightLane.y - pad;
            float lw = Mathf.Max(0f, l1 - l0), rw = Mathf.Max(0f, r1 - r0);
            float x = (R(0f, lw + rw) < lw) ? R(l0, l1) : R(r0, r1);
            b.driftFreq = 2f * Mathf.PI / R(driftPeriod.x, driftPeriod.y);
            b.driftPhase = R(0f, 2f * Mathf.PI);
            b.age = 0f;
            b.baseX = x;
            b.y = NovaImage.Height + r * 1.15f + R(10f, 220f);   // kadrajın altında, görünmeden
            b.speed = Speed(r);
            b.respawned = true;
            b.fadeIn = 1f;
        }

        void Apply(NovaBubble b)
        {
            var p = b.PositionPx;
            b.transform.localPosition = NovaImage.ToWorld(p);
            float s = 1f + breath * Mathf.Sin(b.breathFreq * b.age);
            b.transform.localScale = new Vector3(s, s, 1f);
            float e = b.respawned || !b.fromIllustration ? 0f : 1f - Mathf.SmoothStep(0f, 1f, b.age / Mathf.Max(0.01f, crossfade));
            if (b.exact) { b.exact.color = new Color(1f, 1f, 1f, e); b.exact.enabled = e > 0.001f; }
            if (b.clean) b.clean.color = new Color(1f, 1f, 1f, (1f - e) * b.fadeIn);
        }

        /// <summary>Çeşmenin görseldeki parçaları (piksel dikdörtgenleri: x0, y0, x1, y1).</summary>
        public static readonly Rect[] FountainParts =
        {
            Rect.MinMaxRect(725, 240, 780, 310),   // sivri tepe
            Rect.MinMaxRect(615, 300, 900, 470),   // kitabeli taç
            Rect.MinMaxRect(545, 370, 955, 470),   // yan sütun başları
            Rect.MinMaxRect(455, 465, 1045, 1000), // gövde ve korniş
            Rect.MinMaxRect(455, 975, 1075, 1090), // havuz
            Rect.MinMaxRect(480, 1085, 1060, 1270) // ayak ve basamaklar
        };

        /// <summary>Test için: baloncuk dairesi çeşmenin herhangi bir parçasına değiyor mu?</summary>
        public static bool TouchesFountain(Vector2 p, float r)
        {
            foreach (var q in FountainParts)
            {
                float cx = Mathf.Clamp(p.x, q.xMin, q.xMax), cy = Mathf.Clamp(p.y, q.yMin, q.yMax);
                if ((new Vector2(cx, cy) - p).sqrMagnitude < r * r) return true;
            }
            return false;
        }
    }
}
