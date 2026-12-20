using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace LetheGolu
{
    /// <summary>Hafıza oyununun sahne tarafı: sembolleri gösterir, kapatır, tıklanan taşı kurallara (HafizaMantigi) sorar.</summary>
    public class HafizaOyunu : MonoBehaviour
    {
        public Tas[] taslar; [Tooltip("Ay, yıldız, kum saati, çiçek, kelebek, yaprak")] public Sprite[] semboller;
        [Tooltip("Sembollerin başta açık kaldığı süre (sn)")] public float gostermeSuresi = 4f;
        [Tooltip("Eşleşmeyen taşların açık kaldığı süre (sn)")] public float kapanmaSuresi = .9f;

        public HafizaMantigi Mantik { get; private set; }
        /// <summary>Taşlar şu anda tıklanabilir mi?</summary>
        public bool Acik { get; private set; }
        public event Action<int> CiftBulundu; public event Action Tamamlandi; public event Action<Tas> TasAcildi;
        Tas uzerindeki;

        /// <summary>Başlangıç kıyısında beklerken sönük semboller görünür. Bu dizilim oyundakinden farklıdır.</summary>
        public void Beklet() { Dagit(); foreach (var t in taslar) t.Soluk(); }

        void Dagit() { Mantik = new HafizaMantigi(semboller.Length, UnityEngine.Random.Range(0, int.MaxValue)); foreach (var t in taslar) t.SembolVer(semboller[Mantik.Sembol(t.no)]); }

        public IEnumerator GosterVeBasla()
        {
            foreach (var t in taslar) t.Kapat(); yield return new WaitForSeconds(.45f);
            Dagit(); foreach (var t in taslar.OrderBy(t => t.Yuzey.x)) { t.Ac(); yield return new WaitForSeconds(.06f); }
            yield return new WaitForSeconds(gostermeSuresi);
            foreach (var t in taslar) t.Kapat(); yield return new WaitForSeconds(.35f); Acik = true;
        }

        void Update()
        {
            var u = Acik && !Mantik.KapanmaBekliyor ? TasBul(Girdi.Imlec) : null; if (u && Mantik.Eslesti(u.no)) u = null;
            if (u != uzerindeki) { if (uzerindeki) uzerindeki.Uzerinde(false); uzerindeki = u; if (u) u.Uzerinde(true); }
            if (u && Girdi.Tik) Sec(u);
        }

        Tas TasBul(Vector2 p) { var c = Physics2D.OverlapPoint(p, LayerMask.GetMask("Etkilesim")); return c ? c.GetComponentInParent<Tas>() : null; }

        void Sec(Tas t)
        {
            var s = Mantik.Sec(t.no); if (s == SecimSonucu.Gecersiz) return;
            t.Ac(); TasAcildi?.Invoke(t);
            if (s == SecimSonucu.Eslesmedi) StartCoroutine(Kapat());
            else if (s == SecimSonucu.Eslesti)
            {
                foreach (var x in taslar) if (Mantik.Sembol(x.no) == Mantik.Sembol(t.no)) x.Eslesti();
                CiftBulundu?.Invoke(Mantik.EslesenCift);
                if (Mantik.Tamamlandi) { Acik = false; foreach (var x in taslar) x.tiklamaAlani.enabled = false; Tamamlandi?.Invoke(); }
            }
        }

        IEnumerator Kapat() { yield return new WaitForSeconds(kapanmaSuresi); var (a, b) = Mantik.Kapat(); taslar[a].Kapat(); taslar[b].Kapat(); }
    }
}
