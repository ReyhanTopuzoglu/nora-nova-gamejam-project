using System;
using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Sis katmanı: yoğunluğu aşamalar tamamlandıkça verilen değerlere yumuşakça geçer.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class EvrenSis : MonoBehaviour
    {
        [Serializable] public class Adim { public EvrenAsama stage; [Range(0, 1)] public float opacityAfter; }
        [Range(0, 1)] public float startOpacity = 0.9f;
        public Adim[] steps = new Adim[0];
        static readonly int POpacity = Shader.PropertyToID("_Opacity"), PClock = Shader.PropertyToID("_Clock");
        SpriteRenderer r; MaterialPropertyBlock mpb;

        public void Evaluate(float t)
        {
            if (!r) r = GetComponent<SpriteRenderer>();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            float o = startOpacity;
            foreach (var s in steps) if (s.stage) o = Mathf.Lerp(o, s.opacityAfter, Mathf.SmoothStep(0, 1, s.stage.Normalized(t)));
            r.enabled = o > 0.001f;
            r.GetPropertyBlock(mpb); mpb.SetFloat(POpacity, o); mpb.SetFloat(PClock, t); r.SetPropertyBlock(mpb);
        }
    }
}
