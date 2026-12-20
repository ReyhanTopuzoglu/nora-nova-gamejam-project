using UnityEngine;

namespace DilekAgaci
{
    /// <summary>Dala bağlı kalan kurdele. Her birinin genliği, hızı, fazı ve eğimi ayrıdır.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AgacKurdele : MonoBehaviour
    {
        [Tooltip("Uçtaki salınım (piksel).")] public float genlik = 9f;
        [Range(0.3f, 2)] public float hiz = 1f;
        public float faz;
        [Tooltip("Esintiyle yana yatma (piksel, + sağ).")] public float egim = 2f;
        [HideInInspector] public Vector4 kutu, bag;
        MaterialPropertyBlock b;

        public void Evaluate(AgacRuzgar r)
        {
            var sr = GetComponent<SpriteRenderer>(); b ??= new MaterialPropertyBlock(); sr.GetPropertyBlock(b);
            b.SetVector("_Kutu", kutu); b.SetVector("_Bag", bag); b.SetVector("_Salinim", new Vector4(genlik, hiz, faz, egim)); sr.SetPropertyBlock(b);
            var d = r.Dal(bag); var c = new Vector2(kutu.x + kutu.z, kutu.y + kutu.w) * .5f;
            transform.localPosition = AgacRuzgar.Dunya(c) + new Vector3(d.x, -d.y) / AgacRuzgar.PPU;
        }
    }
}
