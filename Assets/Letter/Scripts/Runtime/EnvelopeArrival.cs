using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Zarfın sahneye süzülerek gelişi: yay çizen bir yol, sönümlenen hafif salınım ve yere yaklaştıkça
    /// toparlanan gölge. Bu bileşen yalnızca kendi Transform'unu ve gölge Transform'unu sürer.
    /// </summary>
    public class EnvelopeArrival : LetterStep
    {
        [Header("Yol (yerel/ebeveyn uzayında)")]
        public Vector3 startPosition = new Vector3(-8.5f, 5.2f, 0f);
        public Vector3 controlPoint = new Vector3(-3.0f, -1.8f, 0f);
        public Vector3 endPosition = Vector3.zero;
        public float startRotation = -18f;
        public float endRotation = 3.17f;
        public float startScale = 0.86f;
        public float endScale = 1f;
        [Tooltip("Yol boyunca yaprak gibi salınım (derece).")]
        public float swayDegrees = 5f;
        public float swayCycles = 1.6f;

        [Header("Gölge")]
        public SpriteRenderer shadow;
        public Vector3 shadowStartOffset = new Vector3(0.55f, -0.9f, 0f);
        public Vector3 shadowEndOffset = new Vector3(0.06f, -0.12f, 0f);
        public float shadowStartAlpha = 0.25f;
        public float shadowEndAlpha = 0.8f;
        public float shadowStartScale = 1.12f;

        void Reset() { duration = 2.6f; }

        public override void Evaluate(float t)
        {
            float p = Progress(Mathf.Max(0f, t));
            float e = LetterEase.OutCubic(p);
            float u = 1f - e;
            Vector3 pos = u * u * startPosition + 2f * u * e * controlPoint + e * e * endPosition;
            float sway = Mathf.Sin(p * Mathf.PI * 2f * swayCycles) * swayDegrees * (1f - LetterEase.OutQuint(p));
            float rot = Mathf.LerpUnclamped(startRotation, endRotation, LetterEase.InOutCubic(p)) + sway;
            float s = Mathf.Lerp(startScale, endScale, LetterEase.OutCubic(p));
            if (t < 0f) { pos = startPosition; rot = startRotation; s = startScale; }

            transform.localPosition = pos;
            transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            transform.localScale = new Vector3(s, s, 1f);

            if (shadow)
            {
                float k = t < 0f ? 0f : LetterEase.InOutSine(p);
                shadow.transform.localPosition = Vector3.Lerp(shadowStartOffset, shadowEndOffset, k);
                float ss = Mathf.Lerp(shadowStartScale, 1f, k);
                shadow.transform.localScale = new Vector3(ss, ss, 1f);
                var c = shadow.color; c.a = Mathf.Lerp(shadowStartAlpha, shadowEndAlpha, k); shadow.color = c;
            }
        }
    }
}
