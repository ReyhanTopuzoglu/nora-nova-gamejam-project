using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Bir aşamaya bağlı, kendi zaman aralığı ve eğrisi olan her şeyin tabanı.</summary>
    public abstract class EvrenOge : MonoBehaviour
    {
        [Tooltip("Bağlı olduğu aşama.")] public EvrenAsama stage;
        [Tooltip("Aşamanın hangi bölümünde oynar (0 = aşama başı, 1 = aşama sonu).")] public Vector2 window = new Vector2(0f, 1f);
        [Tooltip("Geçişin hız eğrisi.")] public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        public float Progress(float t)
        {
            if (!stage) return 1f;
            float a = stage.start + stage.duration * window.x, b = stage.start + stage.duration * window.y;
            return Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01((t - a) / Mathf.Max(0.01f, b - a))));
        }
        public abstract void Evaluate(float t, EvrenSekans seq);
    }
}
