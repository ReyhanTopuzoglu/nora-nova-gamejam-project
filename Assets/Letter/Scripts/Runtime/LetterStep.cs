using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Zamanla sürülen, bağımsız ve tekrar kullanılabilir animasyon adımı.
    /// Evaluate(t): t adımın başlangıcından beri geçen saniye. t &lt; 0 başlangıç pozu, t &gt;= Duration bitiş pozudur.
    /// Adımlar kendi zamanlarını tutmaz; LetterSequence (veya başka bir sahne) onları sürer. Böylece ileri, geri
    /// ve önizleme kaydı aynı kodla, deterministik çalışır.
    /// </summary>
    public abstract class LetterStep : MonoBehaviour
    {
        [Min(0.01f)] [SerializeField] protected float duration = 1f;
        public float Duration { get => duration; set => duration = Mathf.Max(0.01f, value); }

        public abstract void Evaluate(float t);

        /// <summary>0..1 ilerleme.</summary>
        protected float Progress(float t) => LetterEase.Clamp01(t / duration);
    }

    /// <summary>Oyuncu beklerken (ör. mühre tıklanmadan önce) çalışan döngüsel adım.</summary>
    public interface ILetterIdle
    {
        /// <param name="t">Beklemenin başından beri geçen saniye.</param>
        /// <param name="weight">0..1, beklemeden çıkarken yumuşak sönüm için.</param>
        void EvaluateIdle(float t, float weight);
    }
}
