using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Üçe katlanmış parşömeni açar. Üst ve alt paneller kendi menteşelerinde (-1 → 1 Y ölçeği) döner;
    /// arka yüz ön yüze geçerken ışık değişir. Önce üst, sonra alt panel açılır.
    /// </summary>
    public class ParchmentUnfold : LetterStep
    {
        public Transform topHinge;
        public SpriteRenderer topFront, topBack;
        public Transform bottomHinge;
        public SpriteRenderer bottomFront, bottomBack;
        public SpriteRenderer middleFront;
        [Tooltip("Parşömen gölgesi; yüksekliği açılan panellere göre büyür.")]
        public Transform shadow;
        public float panelHeightRatio = 1f / 3f;
        [Range(0f, 1f)] public float topEnd = 0.55f;
        [Range(0f, 1f)] public float bottomStart = 0.42f;
        public float minBrightness = 0.6f;

        void Reset() { duration = 2f; }

        static float Fold(float k) => -Mathf.Cos(Mathf.PI * k); // -1 → 1

        void Panel(Transform hinge, SpriteRenderer front, SpriteRenderer back, float k)
        {
            float s = Fold(LetterEase.InOutCubic(k));
            float sy = Mathf.Abs(s) < 0.002f ? (s >= 0f ? 0.002f : -0.002f) : s;
            if (hinge) hinge.localScale = new Vector3(1f + 0.03f * (1f - Mathf.Abs(s)), sy, 1f);
            float b = Mathf.Lerp(minBrightness, 1f, Mathf.Abs(s));
            if (front) { front.enabled = s >= 0f; front.color = new Color(b, b, b, front.color.a); }
            if (back) { back.enabled = s < 0f; back.color = new Color(b * 0.95f, b * 0.95f, b * 0.95f, back.color.a); }
        }

        public override void Evaluate(float t)
        {
            float p = t < 0f ? 0f : Progress(t);
            float kt = LetterEase.Window(p, 0f, topEnd);
            float kb = LetterEase.Window(p, bottomStart, 1f);
            Panel(topHinge, topFront, topBack, kt);
            Panel(bottomHinge, bottomFront, bottomBack, kb);
            // katlıyken orta panelin ön yüzü örtülüdür
            if (middleFront) middleFront.enabled = kt > 0.5f || kb > 0.5f;
            if (shadow)
            {
                float top = Mathf.Max(0f, Fold(LetterEase.InOutCubic(kt)));
                float bot = Mathf.Max(0f, Fold(LetterEase.InOutCubic(kb)));
                float h = panelHeightRatio * (1f + top + bot);
                shadow.localScale = new Vector3(1f, h, 1f);
                shadow.localPosition = new Vector3(0f, (top - bot) * panelHeightRatio * shadowHalfHeight, 0f);
            }
        }

        [Tooltip("Parşömenin yarı yüksekliği (dünya birimi, ölçek 1'de).")]
        public float shadowHalfHeight = 2.5f;
    }
}
