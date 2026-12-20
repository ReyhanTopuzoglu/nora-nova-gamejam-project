using UnityEngine;

namespace NoraVN
{
    /// <summary>Karttaki karakterin hareket değerleri. Değerleri Animator'daki klipler yazar, burası yalnızca gölgelendiriciye iletir. Kart kapalıyken çalışmaz.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CardFigure : MonoBehaviour
    {
        [Header("Animasyon klipleri yazar")]
        [Range(0, 1)] public float nefes; [Range(0, 1.5f)] public float ruzgar = .5f; [Range(-1, 1)] public float bas; [Tooltip("Başın eğimi (derece).")] public float egim;
        [Tooltip("0 açık, 1 yarım, 2 kapalı.")] public float kapak;
        static readonly int Durum = Shader.PropertyToID("_Durum"), Saat = Shader.PropertyToID("_Saat"); MaterialPropertyBlock b; SpriteRenderer r; float saat;
        public SpriteRenderer Renderer => r ? r : r = GetComponent<SpriteRenderer>();

        void LateUpdate() { saat += Time.deltaTime; Yaz(); }
        public void Yaz()
        {
            b ??= new MaterialPropertyBlock(); Renderer.GetPropertyBlock(b); b.SetVector(Durum, new Vector4(nefes, ruzgar, bas, egim * Mathf.Deg2Rad)); b.SetVector(Saat, new Vector4(saat, kapak)); Renderer.SetPropertyBlock(b);
        }
    }
}
