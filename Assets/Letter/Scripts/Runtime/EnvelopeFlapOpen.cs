using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Zarf kapağını menteşesi etrafında 2.5D olarak açar: kapak Y ekseninde 1'den -1'e döner,
    /// sıfırı geçerken iç yüz görünür ve kapak zarfın arkasına alınır.
    /// Pivot Transform'u kapağın menteşe çizgisinde olmalı; ön ve iç yüz sprite'ları onun çocuklarıdır.
    /// </summary>
    public class EnvelopeFlapOpen : LetterStep
    {
        public Transform pivot;
        public SpriteRenderer front;
        public SpriteRenderer back;
        public SpriteRenderer castShadow;
        public RendererOrderGroup sortingGroup;
        public int closedOrder = 40;
        public int openOrder = 5;
        [Tooltip("Kapak kenara geldiğinde (ekrana en yakın an) hafif genişleme.")]
        public float perspectiveWiden = 0.035f;
        public float minBrightness = 0.62f;
        [Tooltip("Zarfın içinden yayılan sıcak ışık (isteğe bağlı).")]
        public SpriteRenderer innerGlow;
        public float innerGlowAlpha = 0.25f;

        float shadowBaseAlpha = -1f;

        void Reset() { duration = 1.5f; }

        public override void Evaluate(float t)
        {
            if (castShadow && shadowBaseAlpha < 0f) shadowBaseAlpha = castShadow.color.a > 0f ? castShadow.color.a : 1f;
            float p = t < 0f ? 0f : LetterEase.InOutCubic(Progress(t));
            float s = Mathf.Cos(Mathf.PI * p); // 1 → -1
            float edge = 1f - Mathf.Abs(s);
            float sy = Mathf.Abs(s) < 0.002f ? (s >= 0f ? 0.002f : -0.002f) : s;
            if (pivot) pivot.localScale = new Vector3(1f + perspectiveWiden * edge, sy, 1f);
            bool showFront = s >= 0f;
            float b = Mathf.Lerp(minBrightness, 1f, Mathf.Abs(s));
            if (front) { front.enabled = showFront; front.color = new Color(b, b, b, 1f); }
            if (back) { back.enabled = !showFront; float bb = Mathf.Lerp(minBrightness, 1f, Mathf.Abs(s)); back.color = new Color(bb, bb, bb, 1f); }
            if (sortingGroup) sortingGroup.Order = showFront ? closedOrder : openOrder;
            if (castShadow) { var c = castShadow.color; c.a = shadowBaseAlpha * Mathf.Clamp01(s); castShadow.color = c; castShadow.enabled = s > 0.01f; }
            if (innerGlow) { var c = innerGlow.color; c.a = innerGlowAlpha * LetterEase.Smooth(0.3f, 1f, p); innerGlow.color = c; }
        }
    }
}
