using System.Collections;
using System.Linq;
using UnityEngine;

namespace LetheGolu
{
    public enum LetheDurumu { Bekleme, SembolGosterme, Hafiza, YolAciliyor, Gecis, Varis, Bitti }

    /// <summary>Bölümün akışı: kıyıda bekleme, sembolleri gösterme, hafıza oyunu, yolun ışıklanması, taşlardan geçiş, varış.</summary>
    [DefaultExecutionOrder(-50)]
    public class LetheYoneticisi : MonoBehaviour
    {
        public static LetheYoneticisi Ornek { get; private set; }
        public HafizaOyunu hafiza; public NoraHareketi nora; public Arayuz arayuz; public Efektler efekt; public BolumGecisi gecis;
        public LetheDurumu Durum { get; private set; } = LetheDurumu.Bekleme;
        /// <summary>Görsel romanda Esc oyunu kapatmaz, buraya bağlanan işi yapar.</summary>
        public static System.Action CikisIstendi;
        bool girdiHazir;

        void Awake() { Ornek = this; QualitySettings.vSyncCount = 1; }

        IEnumerator Start()
        {
            hafiza.CiftBulundu += arayuz.Ilerleme; hafiza.Tamamlandi += () => StartCoroutine(YoluAc());
            hafiza.TasAcildi += t => { efekt.Halka(t.Yuzey, Efektler.Su); efekt.Parilti(t.Yuzey, 4, 1.1f, Efektler.Altin); };
            nora.Kondu += d => { if (d.tas) { d.tas.Bas(); efekt.Halka(d.Nokta, Efektler.Altin); efekt.Parilti(d.Nokta, 3, 1, Efektler.Altin, .6f); } if (nora.AtlamaSayisi >= 3) arayuz.kontroller.SetActive(false); };
            nora.Havalandi += d => { if (d.tas) efekt.Halka(d.Nokta, Efektler.Su); };
            hafiza.Beklet(); arayuz.yonerge.Metin = arayuz.baslaMetni; yield return arayuz.Iris(true, 1.1f, nora.transform.position + Vector3.up); girdiHazir = true;
        }

        void Update()
        {
            if (Girdi.Cikis) { if (CikisIstendi != null) CikisIstendi(); else Application.Quit(); }
            if (Durum == LetheDurumu.Bekleme && girdiHazir && (Girdi.Tik || Girdi.Onay)) StartCoroutine(Basla());
        }

        IEnumerator Basla()
        {
            Durum = LetheDurumu.SembolGosterme; arayuz.yonerge.Metin = arayuz.izleMetni; yield return hafiza.GosterVeBasla();
            Durum = LetheDurumu.Hafiza; arayuz.yonerge.Metin = arayuz.oynaMetni;
        }

        IEnumerator YoluAc()
        {
            Durum = LetheDurumu.YolAciliyor; yield return new WaitForSeconds(.8f); yield return arayuz.PaneliKapat(); efekt.GoluParlat();
            var sira = hafiza.taslar.OrderBy(t => t.Yuzey.x).ToArray();
            for (int i = 0; i < sira.Length; i++)
            {
                bool mor = i % 2 == 1; var renk = mor ? Efektler.Mor : Efektler.Altin; sira[i].YoluAydinlat(mor); efekt.Halka(sira[i].Yuzey, renk); efekt.Parilti(sira[i].Yuzey, 7, 1.3f, renk, 1.3f); yield return new WaitForSeconds(.2f);
            }
            // kıyıdan geçide giden ana yol: ilk 6 taş
            var yol = hafiza.taslar.OrderBy(t => t.no).Take(6).ToArray(); for (int i = 0; i + 1 < yol.Length; i++) efekt.YolCiz(yol[i].Yuzey, yol[i + 1].Yuzey, i % 2 == 0 ? Efektler.Altin : Efektler.Mor);
            efekt.GecidiParlat(.4f); yield return new WaitForSeconds(.7f); Durum = LetheDurumu.Gecis; nora.Acik = true; arayuz.kontroller.SetActive(true);
        }

        public void HedefeUlasildi(HedefGecidi g) { if (Durum == LetheDurumu.Gecis) StartCoroutine(Varis(g)); }

        IEnumerator Varis(HedefGecidi g)
        {
            Durum = LetheDurumu.Varis; nora.Acik = false; arayuz.kontroller.SetActive(false); while (nora.Hareketli) yield return null;
            yield return nora.Git(g.gecitOnu); nora.Bak(Vector2.up); efekt.GecidiParlat(.62f);
            for (int i = 0; i < 12; i++)
            {
                efekt.Parilti((Vector2)nora.transform.position + Vector2.up * .8f, 3, 2.2f, i % 2 == 0 ? Efektler.Altin : Efektler.Mor, 2.2f);
                if (i % 4 == 0) foreach (var t in hafiza.taslar) if (t.no % 3 == i / 4) efekt.Halka(t.Yuzey, Efektler.Altin);
                yield return new WaitForSeconds(.16f);
            }
            yield return new WaitForSeconds(.4f); yield return arayuz.Iris(false, 1.3f, nora.transform.position + Vector3.up); Durum = LetheDurumu.Bitti; gecis.Gec();
        }
    }
}
