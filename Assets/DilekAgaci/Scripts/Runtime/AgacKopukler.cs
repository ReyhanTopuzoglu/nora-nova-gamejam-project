using System;
using UnityEngine;

namespace DilekAgaci
{
    /// <summary>Sabun köpüğü yapraklar. Ağaçtakiler dallarla birlikte, serbest olanlar daha geniş ve yavaş süzülür.</summary>
    public class AgacKopukler : MonoBehaviour
    {
        public enum Tur { Dal, Serbest, Zemin, Kose, OnPlan, Sabit }
        [Serializable] public class Kopuk { public Transform nesne; public Vector2 px; public float yaricap, faz; public Tur tur; public SpriteRenderer resim; [NonSerialized] public float boy = 1, vurgu; }
        [Range(0, 3), Tooltip("Köpük hareketinin miktarı.")] public float miktar = 1f;
        [Range(0.2f, 2), Tooltip("Süzülme hızı.")] public float hiz = 1f;
        public Kopuk[] kopukler = new Kopuk[0];

        public void Evaluate(AgacRuzgar r)
        {
            float t = r.Saat * hiz;
            foreach (var k in kopukler)
            {
                if (k == null || !k.nesne) continue;
                if (k.tur == Tur.Sabit) { k.nesne.localPosition = AgacRuzgar.Dunya(k.px); k.nesne.localScale = Vector3.one * (k.boy * (1 + .06f * k.vurgu)); continue; }   // kadraj kenarında kesilenler
                float a = k.tur == Tur.Serbest ? 6.5f : k.tur == Tur.Zemin ? 1.8f : 1.1f, f = k.faz;
                var d = new Vector2(Mathf.Sin(t * .62f + f) * .7f + Mathf.Sin(t * 1.07f + f * 2.3f) * .3f, Mathf.Sin(t * .78f + f * 1.7f) * .75f + Mathf.Sin(t * 1.31f + f) * .25f) * (a * miktar * (.6f + .4f * r.Guc));
                if (k.tur == Tur.Dal || k.tur == Tur.Serbest) d += r.Dal(k.px); else if (k.tur == Tur.Kose) d += r.Kose(k.px);
                k.nesne.localPosition = AgacRuzgar.Dunya(k.px) + new Vector3(d.x, -d.y) / AgacRuzgar.PPU;
                float s = 1 + Mathf.Sin(t * 1.15f + f * 3f) * .008f * miktar;
                float b = k.boy * (1 + .06f * k.vurgu); k.nesne.localScale = new Vector3(s * b, (2 - s) * b, 1);
                k.nesne.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .7f + f * 2f) * (k.tur == Tur.Serbest ? 5f : 1.2f) * miktar);
            }
        }
    }
}
