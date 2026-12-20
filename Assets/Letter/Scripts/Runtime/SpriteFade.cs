using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Bir veya birkaç sprite'ı süre boyunca soldurur, isteğe bağlı hafifçe kaydırır (süslerin çözülmesi gibi).</summary>
    public class SpriteFade : LetterStep
    {
        public SpriteRenderer[] targets = new SpriteRenderer[0];
        public float fromAlpha = 1f;
        public float toAlpha = 0f;
        [Tooltip("Süre boyunca yerel kayma.")]
        public Vector3 drift = new Vector3(0f, 0.06f, 0f);
        public Transform driftTarget;
        Vector3 home; bool homeSet;

        void Reset() { duration = 1.4f; }

        public override void Evaluate(float t)
        {
            if (driftTarget && !homeSet) { home = driftTarget.localPosition; homeSet = true; }
            float k = t < 0f ? 0f : LetterEase.InOutSine(Progress(t));
            float a = Mathf.Lerp(fromAlpha, toAlpha, k);
            foreach (var sr in targets)
            {
                if (!sr) continue;
                var c = sr.color; c.a = a; sr.color = c;
                sr.enabled = a > 0.001f;
            }
            if (driftTarget) driftTarget.localPosition = home + drift * k;
        }
    }
}
