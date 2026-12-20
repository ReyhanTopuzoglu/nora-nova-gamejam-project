using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Oyuncu beklerken mührün etrafında nefes alan hafif altın parıltı ve çok küçük bir büyüme.</summary>
    public class SealHintPulse : MonoBehaviour, ILetterIdle
    {
        public SpriteRenderer glow;
        public Transform sealVisual;
        public Color glowColor = new Color(1f, 0.82f, 0.45f, 1f);
        public float maxAlpha = 0.22f;
        public float period = 2.2f;
        public float scaleAmount = 0.012f;

        public void EvaluateIdle(float t, float weight)
        {
            float wave = 0.5f - 0.5f * Mathf.Cos(t / period * Mathf.PI * 2f);
            if (glow)
            {
                var c = glowColor; c.a = maxAlpha * wave * weight; glow.color = c;
                float s = 1f + 0.08f * wave;
                glow.transform.localScale = new Vector3(s, s, 1f) * glowBaseScale;
            }
            if (sealVisual)
            {
                float s = 1f + scaleAmount * wave * weight;
                sealVisual.localScale = new Vector3(s, s, 1f);
            }
        }

        [Tooltip("Parıltı sprite'ının temel ölçeği.")]
        public float glowBaseScale = 2.4f;
    }
}
