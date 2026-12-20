using Nora.Letter;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nora.Fire
{
    /// <summary>Alevin eve, ağaca ve bahçeye düşen titrek ışığı (TickPulse/MetalSheen gibi Light2D kullanır).</summary>
    [RequireComponent(typeof(Light2D))]
    public class FireLight : LetterStep
    {
        public float peak = 1.2f;
        [Range(0f, 1f)] public float flicker = 0.35f;
        public float flickerSpeed = 5f;
        public float seed;
        Light2D l;

        public override void Evaluate(float t)
        {
            if (!l) l = GetComponent<Light2D>();
            float w = Mathf.Max(0f, t) * flickerSpeed;
            float n = Mathf.PerlinNoise(seed * 13.7f + 0.3f, w) * 0.7f + Mathf.PerlinNoise(seed * 5.1f + 9f, w * 2.7f) * 0.3f;
            l.intensity = t <= 0f ? 0f : peak * LetterEase.InOutSine(Progress(t)) * (1f - flicker + flicker * 2f * n);
        }
    }
}
