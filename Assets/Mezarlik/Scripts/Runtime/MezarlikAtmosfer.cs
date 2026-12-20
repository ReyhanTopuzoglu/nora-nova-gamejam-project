using UnityEngine;
using UnityEngine.Rendering;

namespace Nora.Mezarlik
{
    /// <summary>Mezarlığın havası: rüzgâr, uzaklık pusu, ortam ışığı ve sahnenin kendi 3B çizim ayarı (Nora'nın ortak ayarı 2B'dir; sahne kapanınca geri gelir).</summary>
    [ExecuteAlways, DefaultExecutionOrder(-1000)]
    public class MezarlikAtmosfer : MonoBehaviour
    {
        [Header("Rüzgâr")]
        public Vector2 yon = new Vector2(0.86f, 0.5f); [Range(0f, 0.2f)] public float guc = 0.035f; [Range(0f, 1.5f)] public float esinti = 0.6f;
        [Tooltip("Rüzgâr sesi (isteğe bağlı): esintiyle birlikte hafifçe yükselir")] public AudioSource ruzgarSesi; [Range(0f, 1f)] public float ses = 0.32f;
        [Header("Pus ve gölge")]
        public Color pus = new Color(0.74f, 0.79f, 0.78f); [Range(0f, 0.03f)] public float pusYogunlugu = 0.0062f; public Color golgeTonu = new Color(1f, 0.97f, 1.03f);
        [Header("Ortam ışığı")]
        [ColorUsage(false, true)] public Color ustten = new Color(0.60f, 0.66f, 0.76f); [ColorUsage(false, true)] public Color yandan = new Color(0.56f, 0.56f, 0.58f); [ColorUsage(false, true)] public Color alttan = new Color(0.40f, 0.39f, 0.31f);
        [Header("Çizim")] public RenderPipelineAsset sahneURP;

        /// <summary>Çiçek bırakılırken rüzgârı kısa süre artırmak için 0..1.</summary>
        public float EkEsinti { get; set; }
        static readonly int W = Shader.PropertyToID("_MzRuzgar"), S = Shader.PropertyToID("_MzSisRenk"), G = Shader.PropertyToID("_MzGolgeRenk");
        RenderPipelineAsset onceki; bool degisti; float zaman, ek;

        void OnEnable() { CizimiDegistir(); Uygula(); }
        void CizimiDegistir()
        {
            if (degisti || !Application.isPlaying || RenderPipelineManager.currentPipeline == null || !sahneURP || QualitySettings.renderPipeline == sahneURP) return;
            onceki = QualitySettings.renderPipeline; QualitySettings.renderPipeline = sahneURP; degisti = true;
        }
        void OnDisable() { if (degisti) { QualitySettings.renderPipeline = onceki; degisti = false; } }
        void Update() { CizimiDegistir(); Uygula(); }

        public void Uygula()
        {
            float dt = Application.isPlaying ? Time.deltaTime : 0f; ek = Mathf.MoveTowards(ek, EkEsinti, dt * 0.5f);
            float e = Application.isPlaying ? Mathf.PerlinNoise(2.7f, Time.time * 0.11f) : 0.5f; float g = guc * (1f - esinti * 0.5f + esinti * e + ek * 0.9f); zaman += dt * (1f + ek * 0.4f);
            var y = yon.normalized; Shader.SetGlobalVector(W, new Vector4(y.x, y.y, g, zaman)); Color p = pus.linear; p.a = pusYogunlugu; Shader.SetGlobalVector(S, p); Shader.SetGlobalVector(G, golgeTonu);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = ustten; RenderSettings.ambientEquatorColor = yandan; RenderSettings.ambientGroundColor = alttan;
            if (ruzgarSesi && Application.isPlaying) ruzgarSesi.volume = ses * (0.65f + 0.5f * e + 0.35f * ek);
        }
    }
}
