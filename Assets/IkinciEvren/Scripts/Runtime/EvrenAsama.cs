using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Sekansın bir aşaması (Köprü, Ağaçlar, Zemin...). Başlangıç ve süreyi değiştirmek altındaki bütün katmanları birlikte kaydırır/uzatır.</summary>
    public class EvrenAsama : MonoBehaviour
    {
        [Tooltip("Aşamanın başladığı saniye.")] public float start;
        [Tooltip("Aşamanın süresi (saniye).")] public float duration = 3f;
        public float End => start + duration;
        public float Normalized(float t) => Mathf.Clamp01((t - start) / Mathf.Max(0.01f, duration));
    }
}
