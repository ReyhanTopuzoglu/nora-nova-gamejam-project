using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Görselin tek bir katmanı. Belirmesi sıra haritasıyla yumuşakça ilerler; ayarları malzemesindedir.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class EvrenKatman : EvrenOge
    {
        static readonly int PProgress = Shader.PropertyToID("_Progress"), PRim = Shader.PropertyToID("_Rim"), PClock = Shader.PropertyToID("_Clock"), PGap = Shader.PropertyToID("_Gap");
        [Range(0, 1), Tooltip("Katmanın en yüksek saydamlığı.")] public float opacity = 1f;
        [Tooltip("Bu katman, aşağıdaki komşular gelene kadar onların çevresinde yumuşakça sise karışır.")] public EvrenKatman waitPassage, waitFountain, waitTower;
        SpriteRenderer r; MaterialPropertyBlock mpb;

        public override void Evaluate(float t, EvrenSekans seq)
        {
            if (!r) r = GetComponent<SpriteRenderer>();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            float p = Progress(t);
            r.enabled = p > 0.0005f;
            if (!r.enabled) return;
            r.GetPropertyBlock(mpb);
            mpb.SetFloat(PProgress, p); mpb.SetFloat(PRim, seq.RimOpening(t)); mpb.SetFloat(PClock, t);
            mpb.SetVector(PGap, new Vector4(waitPassage ? waitPassage.Progress(t) : 1, waitFountain ? waitFountain.Progress(t) : 1, waitTower ? waitTower.Progress(t) : 1, 1));
            r.SetPropertyBlock(mpb);
            r.color = new Color(1, 1, 1, opacity);
        }
    }
}
