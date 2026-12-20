using System.Collections.Generic;
using UnityEngine;

namespace NarAgaci
{
    /// <summary>
    /// Sahnedeki rüzgâr. Hafif bir esintiyle başlar, zaman zaman yumuşakça güçlenip tekrar diner.
    /// Esinti dalgası ağacın ve otların üzerinden soldan sağa geçer. Değerleri NarAgaci/WindSprite
    /// gölgelendiricisine global olarak gönderir.
    /// Nar düşüşünden tamamen bağımsızdır: düşen narın kullandığı CurrentStrength ve WindTime,
    /// buradaki yeni esinti ve genlik ayarlarından etkilenmez (eski, onaylanmış davranış aynen korunur).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class NarWindController : MonoBehaviour
    {
        [Header("Rüzgâr")]
        [Tooltip("Rüzgârı açar / kapatır (nar animasyonunu etkilemez). Kapatınca hareket yumuşakça durur.")]
        public bool windEnabled = true;
        [Tooltip("Genel rüzgâr şiddeti: bütün hareket miktarlarını çarpar. 0 = durgun, 1 = varsayılan, 2 = çok belirgin.")]
        [Range(0f, 2f)] public float strength = 1f;
        [Tooltip("Yaprak ve ot salınımının temposu.")]
        [Range(0.2f, 2f)] public float speed = 1f;

        [Header("Esintiler (şiddet dalgaları)")]
        [Tooltip("Esinti yokken her zaman var olan hafif esinti seviyesi.")]
        [Range(0f, 1f)] public float calmLevel = 0.3f;
        [Tooltip("Sahne başladıktan kaç saniye sonra ilk güçlü esinti gelsin.")]
        [Min(0f)] public float firstGustDelay = 3f;
        [Tooltip("İki güçlü esinti arasındaki en kısa ve en uzun süre (sn).")]
        public Vector2 gustInterval = new Vector2(5f, 10f);
        [Tooltip("Güçlü esintinin en düşük ve en yüksek gücü (sakin seviyenin üstüne eklenir).")]
        public Vector2 gustPower = new Vector2(0.45f, 0.85f);
        [Tooltip("Esintinin güçlenme süresi (sn). Uzun = daha yumuşak başlangıç.")]
        [Range(0.3f, 5f)] public float gustRiseTime = 1.8f;
        [Tooltip("Esintinin en güçlü halde kalma süresi (sn).")]
        [Range(0f, 5f)] public float gustHoldTime = 1.2f;
        [Tooltip("Esintinin dinme süresi (sn). Uzun = daha yumuşak dönüş.")]
        [Range(0.3f, 8f)] public float gustFallTime = 3.2f;
        [Tooltip("Esinti dalgasının resmin solundan sağına geçme süresi (sn).")]
        [Range(0f, 1.5f)] public float gustTravelTime = 1.2f;
        [Tooltip("Esintilerin rastgele sırası. Aynı sayı her seferinde aynı esinti düzenini verir.")]
        public int seed = 7;

        [Header("Hareket miktarı (piksel, şiddet 1 ve en güçlü esintide)")]
        [Tooltip("Yaprakların ve ince dalların rüzgâr yönüne eğilmesi.")]
        [Range(0f, 12f)] public float leafLean = 5f;
        [Tooltip("Yaprak öbeklerinin kendi yönlerinde dalgalanması.")]
        [Range(0f, 8f)] public float leafFlutter = 2.6f;
        [Tooltip("Uzun otların rüzgâr yönüne eğilmesi.")]
        [Range(0f, 14f)] public float grassLean = 7f;
        [Tooltip("Otların küçük kıpırtısı.")]
        [Range(0f, 6f)] public float grassFlutter = 1.4f;

        [Tooltip("Değişiklikleri Scene görünümünde de göster (oyun dışında hareket etmez).")]
        public bool previewInEditMode = true;

        // Düşen narın asılıyken kullandığı eski rüzgâr değerleri. Bu alanlar ve hesap değiştirilmedi;
        // yeni ayarlardan bağımsız tutulur ki narın zamanlaması ve fiziği aynen kalsın.
        [SerializeField, HideInInspector] float gustAmount = 0.35f;
        [SerializeField, HideInInspector] float gustFrequency = 0.12f;

        /// <summary>Düşen narın asılıyken kullandığı şiddet (eski davranış, 0 kapalıyken).</summary>
        public float CurrentStrength { get; private set; }
        /// <summary>Düşen narın asılıyken kullandığı saat (eski davranış).</summary>
        public float WindTime { get; private set; }
        /// <summary>O anki esinti seviyesi (yalnızca görsel rüzgâr).</summary>
        public float CurrentGust { get; private set; }

        static readonly int TimeId = Shader.PropertyToID("_NarWindTime");
        static readonly int FlutterId = Shader.PropertyToID("_NarFlutterTime");
        static readonly int StrengthId = Shader.PropertyToID("_NarWindStrength");
        static readonly int GustId = Shader.PropertyToID("_NarGust");
        static readonly int GustStepId = Shader.PropertyToID("_NarGustStep");
        static readonly int TravelId = Shader.PropertyToID("_NarGustTravel");
        static readonly int LeafLeanId = Shader.PropertyToID("_NarLeafLean");
        static readonly int LeafFlutterId = Shader.PropertyToID("_NarLeafFlutter");
        static readonly int GrassLeanId = Shader.PropertyToID("_NarGrassLean");
        static readonly int GrassFlutterId = Shader.PropertyToID("_NarGrassFlutter");

        const int HistoryLength = 16;
        const float HistoryStep = 0.1f;

        struct Gust { public float start, rise, hold, fall, power; }
        readonly List<Gust> gusts = new List<Gust>();
        readonly float[] history = new float[HistoryLength];
        System.Random rng;
        float legacyGustClock, legacySmoothed = -1f;
        float clock, nextGust, flutterTime, historyAcc, visualOn = -1f;

        void OnEnable()
        {
            legacySmoothed = -1f;
            rng = new System.Random(seed);
            gusts.Clear(); clock = 0f; nextGust = firstGustDelay; visualOn = -1f;
            for (int i = 0; i < HistoryLength; i++) history[i] = calmLevel;
            Push(0f);
        }

        void OnDisable()
        {
            CurrentStrength = 0f;
            Shader.SetGlobalFloat(StrengthId, 0f);
        }

        void Update() => Push(Application.isPlaying ? Time.deltaTime : 0f);

        void Push(float dt)
        {
            LegacyForFruit(dt);

            // --- Görsel rüzgâr: esinti zarfı ---
            clock += dt;
            while (clock >= nextGust)
            {
                float r() => (float)rng.NextDouble();
                gusts.Add(new Gust
                {
                    start = nextGust,
                    rise = gustRiseTime * Mathf.Lerp(0.75f, 1.25f, r()),
                    hold = gustHoldTime * Mathf.Lerp(0.5f, 1.5f, r()),
                    fall = gustFallTime * Mathf.Lerp(0.8f, 1.25f, r()),
                    power = Mathf.Lerp(gustPower.x, gustPower.y, r())
                });
                nextGust += Mathf.Max(0.5f, Mathf.Lerp(gustInterval.x, gustInterval.y, r()));
            }
            float env = calmLevel * (1f + 0.25f * (Mathf.PerlinNoise(clock * 0.23f, 3.3f) - 0.5f) * 2f);
            for (int i = gusts.Count - 1; i >= 0; i--)
            {
                var g = gusts[i]; float t = clock - g.start;
                float v;
                if (t < g.rise) v = Mathf.SmoothStep(0f, 1f, t / g.rise);
                else if (t < g.rise + g.hold) v = 1f - 0.08f * Mathf.Sin((t - g.rise) / Mathf.Max(0.01f, g.hold) * Mathf.PI);
                else if (t < g.rise + g.hold + g.fall) v = 1f - Mathf.SmoothStep(0f, 1f, (t - g.rise - g.hold) / g.fall);
                else { gusts.RemoveAt(i); continue; }
                env += g.power * v;
            }
            env = Mathf.Min(env, 1.4f);
            CurrentGust = env;

            // Aç / kapa yumuşak geçsin.
            float onTarget = windEnabled && (Application.isPlaying || previewInEditMode) ? 1f : 0f;
            visualOn = visualOn < 0f || dt <= 0f ? onTarget : Mathf.MoveTowards(visualOn, onTarget, dt / 1.5f);

            flutterTime += dt * speed * (0.75f + 0.5f * env);

            historyAcc += dt;
            while (historyAcc >= HistoryStep)
            {
                historyAcc -= HistoryStep;
                for (int i = HistoryLength - 1; i > 0; i--) history[i] = history[i - 1];
            }
            history[0] = env;

            Shader.SetGlobalFloat(TimeId, WindTime);
            Shader.SetGlobalFloat(FlutterId, flutterTime);
            Shader.SetGlobalFloat(StrengthId, strength * Mathf.SmoothStep(0f, 1f, visualOn));
            Shader.SetGlobalFloatArray(GustId, history);
            Shader.SetGlobalFloat(GustStepId, HistoryStep);
            Shader.SetGlobalFloat(TravelId, gustTravelTime);
            Shader.SetGlobalFloat(LeafLeanId, leafLean);
            Shader.SetGlobalFloat(LeafFlutterId, leafFlutter);
            Shader.SetGlobalFloat(GrassLeanId, grassLean);
            Shader.SetGlobalFloat(GrassFlutterId, grassFlutter);
        }

        // Önceki sürümün hesabı, varsayılan şiddet (1) ve hızla (1) birebir aynı sonuç verir.
        void LegacyForFruit(float dt)
        {
            WindTime += dt;
            legacyGustClock += dt * gustFrequency;
            float n = Mathf.PerlinNoise(legacyGustClock, 0.37f) * 0.7f + Mathf.PerlinNoise(legacyGustClock * 2.7f, 5.1f) * 0.3f;
            float target = windEnabled ? Mathf.Max(0f, 1f + gustAmount * (n - 0.5f) * 2f) : 0f;
            if (!Application.isPlaying && !previewInEditMode) target = 0f;
            legacySmoothed = legacySmoothed < 0f || dt <= 0f ? target : Mathf.Lerp(legacySmoothed, target, 1f - Mathf.Exp(-dt * 1.5f));
            CurrentStrength = legacySmoothed;
        }
    }
}
