using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Bir Transform'u yerel uzayda A pozundan B pozuna taşır (ör. zarfın aşağı çekilmesi).</summary>
    public class TransformMove : LetterStep
    {
        public Transform target;
        public Vector3 fromPosition;
        public Vector3 toPosition;
        public float fromRotation;
        public float toRotation;
        public enum Curve { InOutSine, InCubic, OutCubic, InOutCubic }
        public Curve curve = Curve.InOutCubic;
        [Tooltip("İsteğe bağlı: hareketle birlikte kararan sprite'lar.")]
        public SpriteRenderer[] dim = new SpriteRenderer[0];
        public float toBrightness = 1f;

        void Reset() { duration = 1.5f; target = transform; }

        float Ease(float p)
        {
            switch (curve)
            {
                case Curve.InCubic: return LetterEase.InCubic(p);
                case Curve.OutCubic: return LetterEase.OutCubic(p);
                case Curve.InOutSine: return LetterEase.InOutSine(p);
                default: return LetterEase.InOutCubic(p);
            }
        }

        public override void Evaluate(float t)
        {
            if (!target) return;
            float k = t < 0f ? 0f : Ease(Progress(t));
            target.localPosition = Vector3.LerpUnclamped(fromPosition, toPosition, k);
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(fromRotation, toRotation, k));
            float b = Mathf.Lerp(1f, toBrightness, k);
            foreach (var sr in dim) if (sr) { var c = sr.color; sr.color = new Color(b, b, b, c.a); }
        }
    }
}
