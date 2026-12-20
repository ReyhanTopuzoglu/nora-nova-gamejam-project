using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Gizli piksel yazıyı belirtir, ardından bozulma döngüsünü süresiz sürer.</summary>
    public class PixelTextRevealStep : LetterStep
    {
        public PixelGlyphText target;

        void Reset() { duration = 1.6f; }

        public override void Evaluate(float t)
        {
            if (!target) return;
            target.SelfAnimate = false;
            target.Reveal = t < 0f ? 0f : LetterEase.InOutSine(Progress(t));
            target.AnimTime = Mathf.Max(0f, t);
            target.Rebuild();
        }
    }
}
