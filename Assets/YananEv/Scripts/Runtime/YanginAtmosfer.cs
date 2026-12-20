using UnityEngine;
using UnityEngine.Rendering;

namespace Nora.YananEv
{
    /// <summary>Evin havası: duman yoğunluğu, ortam ışığı ve sahnenin kendi 3B URP ayarı.</summary>
    [ExecuteAlways, DefaultExecutionOrder(-1000)]
    public class YanginAtmosfer : MonoBehaviour
    {
        [Header("Duman")]
        public Color dumanRengi = new Color(0.10f, 0.055f, 0.035f);
        [ColorUsage(false, true)] public Color isiRengi = new Color(0.27f, 0.085f, 0.022f);
        [Range(0f, 0.2f)] public float yogunluk = 0.045f;
        [Range(0f, 0.6f)] public float tavanYogunlugu = 0.16f;
        public Vector2 tavanAraligi = new Vector2(1.7f, 3.1f);
        [Header("Ortam ışığı")]
        [ColorUsage(false, true)] public Color ustten = new Color(0.30f, 0.11f, 0.035f);
        [ColorUsage(false, true)] public Color yandan = new Color(0.22f, 0.085f, 0.032f);
        [ColorUsage(false, true)] public Color alttan = new Color(0.12f, 0.045f, 0.018f);
        [Range(0f, 0.5f)] public float titreme = 0.12f;
        [Header("Çizim"), Tooltip("Nora'nın ortak URP ayarı 2B'dir. Bu sahne açıkken kendi 3B ayarı kullanılır, kapanınca eskisi geri gelir.")]
        public RenderPipelineAsset sahneURP;

        static readonly int R = Shader.PropertyToID("_YEDumanRenk"), I = Shader.PropertyToID("_YEIsiRenk"), D = Shader.PropertyToID("_YEDuman");
        RenderPipelineAsset onceki; bool degistirdi;

        void OnEnable()
        {
            if (Application.isPlaying && RenderPipelineManager.currentPipeline != null) CizimiDegistir();   // derlemenin ilk sahnesiyse çizim hattı henüz kurulmamıştır: Update'te değişir
            Uygula(1f);
        }
        void CizimiDegistir()
        {
            if (degistirdi || !sahneURP || QualitySettings.renderPipeline == sahneURP) return;
            onceki = QualitySettings.renderPipeline; QualitySettings.renderPipeline = sahneURP; degistirdi = true;
        }
        void OnDisable() { if (degistirdi) { QualitySettings.renderPipeline = onceki; degistirdi = false; } }
        void Update() { if (Application.isPlaying && RenderPipelineManager.currentPipeline != null) CizimiDegistir(); Uygula(Application.isPlaying ? 1f + titreme * (Mathf.PerlinNoise(3.1f, Time.time * 3.1f) * 2f - 1f) : 1f); }

        public void Uygula(float t)
        {
            Shader.SetGlobalColor(R, dumanRengi); Shader.SetGlobalColor(I, isiRengi * t); Shader.SetGlobalVector(D, new Vector4(yogunluk, tavanYogunlugu, tavanAraligi.x, tavanAraligi.y));
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = ustten * t; RenderSettings.ambientEquatorColor = yandan * t; RenderSettings.ambientGroundColor = alttan * t;
        }
    }
}
