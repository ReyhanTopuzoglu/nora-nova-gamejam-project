using UnityEngine;

namespace LumiLabirent
{
    /// <summary>En yakın etkileşimli nesneyi bulur, üstünde E işaretini gösterir, tuşla tetikler.</summary>
    public class OyuncuEtkilesimi : MonoBehaviour
    {
        public float menzil = 1.5f;
        public SpriteRenderer isaret;
        public bool Acik { get; set; }
        public Etkilesimli Yakin { get; private set; }
        static readonly Collider2D[] tampon = new Collider2D[16];
        ContactFilter2D suzgec;

        void Awake() { suzgec = new ContactFilter2D { useTriggers = true }; suzgec.SetLayerMask(LayerMask.GetMask("Etkilesim")); }

        void Update()
        {
            var yeni = Acik ? EnYakin() : null;
            if (yeni != Yakin) { if (Yakin) Yakin.Uzaklasildi(); Yakin = yeni; if (Yakin) Yakin.Yaklasildi(); }
            isaret.enabled = Yakin;
            if (!Yakin) return;
            float z = Mathf.Round(Mathf.Sin(Time.time * 4) * 1.4f) / 16f;
            isaret.transform.position = (Vector3)Yakin.IsaretNoktasi + Vector3.up * z;
            if (Girdi.Etkilesim) Yakin.Etkiles();
        }

        Etkilesimli EnYakin()
        {
            Vector2 p = (Vector2)transform.position + Vector2.up * .3f; Etkilesimli iyi = null; float en = float.MaxValue;
            int n = Physics2D.OverlapCircle(p, menzil, suzgec, tampon);
            for (int i = 0; i < n; i++)
            {
                var e = tampon[i].GetComponentInParent<Etkilesimli>(); if (!e || !e.Etkin) continue;
                float m = (tampon[i].ClosestPoint(p) - p).sqrMagnitude + Mathf.Abs(tampon[i].bounds.center.x - p.x) * .05f;
                if (m < en) { en = m; iyi = e; }
            }
            return iyi;
        }
    }
}
