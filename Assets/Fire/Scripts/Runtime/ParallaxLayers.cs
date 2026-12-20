using System;
using Nora.Letter;
using UnityEngine;

namespace Nora.Fire
{
    /// <summary>Katmanları kameranın kaymasına göre oynatarak 2.5D derinlik verir. Sequence listesinde kamera adımından sonra durmalıdır.</summary>
    public class ParallaxLayers : LetterStep
    {
        [Serializable]
        public class Layer
        {
            public Transform target;
            [Tooltip("+ kamerayla gider (uzak), - ters gider (yakın).")] public float factor;
        }
        public Layer[] layers = new Layer[0];
        public Camera targetCamera;
        [Header("Hafif süzülme")] public Vector2 driftAmplitude = new Vector2(0.05f, 0.02f);
        public float driftPeriod = 11f;

        public override void Evaluate(float t)
        {
            if (!targetCamera) return;
            float w = Mathf.Max(0f, t) * Mathf.PI * 2f / Mathf.Max(0.1f, driftPeriod);
            Vector2 c = (Vector2)targetCamera.transform.position + new Vector2(Mathf.Sin(w) * driftAmplitude.x, Mathf.Sin(w * 0.7f) * driftAmplitude.y);
            foreach (var l in layers) if (l.target) l.target.localPosition = new Vector3(c.x * l.factor, c.y * l.factor, 0f);
        }
    }
}
