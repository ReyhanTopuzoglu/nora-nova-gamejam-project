using UnityEngine;

namespace NarAgaci
{
    /// <summary>
    /// Arka plandaki bahçe rüzgârı sesi. İki farklı uzunlukta döngü (47 sn rüzgâr gövdesi, 53 sn seyrek yaprak hışırtısı)
    /// birlikte çalar; bu yüzden tekrar ettiği fark edilmez. Rüzgâr animasyonunu okur ama ona hiçbir şey yazmaz:
    /// esinti güçlendiğinde ses de yumuşakça yoğunlaşır.
    /// </summary>
    [DisallowMultipleComponent]
    public class NarWindAudio : MonoBehaviour
    {
        [Tooltip("Sesin takip edeceği rüzgâr (yalnızca okunur).")]
        public NarWindController wind;
        public AudioSource bedSource;
        public AudioSource leavesSource;

        [Header("Ses seviyeleri")]
        [Tooltip("Rüzgâr sesinin genel seviyesi.")]
        [Range(0f, 1f)] public float masterVolume = 0.7f;
        [Tooltip("Rüzgâr gövdesi (alçak, yumuşak uğultu) sakin anlarda.")]
        [Range(0f, 1f)] public float bedCalmVolume = 0.45f;
        [Tooltip("Rüzgâr gövdesi en güçlü esintide.")]
        [Range(0f, 1f)] public float bedGustVolume = 0.55f;
        [Tooltip("Yaprak ve ot hışırtısı sakin anlarda.")]
        [Range(0f, 1f)] public float leavesCalmVolume = 0.4f;
        [Tooltip("Yaprak ve ot hışırtısı en güçlü esintide.")]
        [Range(0f, 1f)] public float leavesGustVolume = 0.55f;

        [Header("Davranış")]
        [Tooltip("Esinti güçlendiğinde ses de koyulaşıp parlaklaşsın (alçak geçiren filtre açılır).")]
        public bool brightenWithGusts = false;
        [Tooltip("Ses seviyesinin esintiye ne kadar çabuk uyacağı (sn).")]
        [Range(0.05f, 3f)] public float response = 3.5f;
        [Tooltip("Sahne başında sesin yavaşça açılma süresi (sn).")]
        [Range(0f, 5f)] public float fadeInTime = 4f;
        [Tooltip("Wind Enabled kapatılınca rüzgâr sesi de yavaşça kısılsın.")]
        public bool followWindEnabled = true;
        [Tooltip("Her oynatmada döngülere farklı bir noktadan başla (tekrar daha da az fark edilir).")]
        public bool randomStartPoint = true;

        public float CurrentLevel { get; private set; }

        AudioLowPassFilter bedFilter;
        float level, fade, on = 1f;

        void Start()
        {
            if (bedSource) bedFilter = bedSource.GetComponent<AudioLowPassFilter>();
            StartLoop(bedSource); StartLoop(leavesSource);
            level = Target();
            Apply(0f);
        }

        void StartLoop(AudioSource s)
        {
            if (!s || !s.clip) return;
            s.loop = true; s.playOnAwake = false; s.volume = 0f;
            if (randomStartPoint) s.timeSamples = Random.Range(0, s.clip.samples);
            s.Play();
        }

        float Target()
        {
            if (!wind) return 0.3f;
            // Sakin seviye 0, en güçlü esinti 1.
            float top = wind.calmLevel + Mathf.Max(0.05f, wind.gustPower.y);
            return Mathf.Clamp01(Mathf.InverseLerp(wind.calmLevel * 0.85f, top, wind.CurrentGust));
        }

        void Update() => Apply(Time.deltaTime);

        void Apply(float dt)
        {
            level = dt <= 0f ? level : Mathf.Lerp(level, Target(), 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, response)));
            fade = fadeInTime <= 0f ? 1f : Mathf.Min(1f, fade + dt / fadeInTime);
            bool active = !followWindEnabled || !wind || (wind.windEnabled && wind.isActiveAndEnabled);
            on = Mathf.MoveTowards(on, active ? 1f : 0f, dt / 1.5f);
            float k = Mathf.SmoothStep(0f, 1f, fade) * on * masterVolume;
            CurrentLevel = level;
            if (bedSource) bedSource.volume = k * Mathf.Lerp(bedCalmVolume, bedGustVolume, level);
            if (leavesSource) leavesSource.volume = k * Mathf.Lerp(leavesCalmVolume, leavesGustVolume, level * level);
            if (bedFilter) bedFilter.cutoffFrequency = brightenWithGusts ? Mathf.Lerp(900f, 2600f, level) : 2600f;
        }
    }
}
