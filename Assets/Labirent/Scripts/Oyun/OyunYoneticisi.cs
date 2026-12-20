using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LumiLabirent
{
    public enum OyunDurumu { Baslangic, Belirme, Oynanis, Duraklama, Gecis, Bitis, Harita }

    /// <summary>Oyunun durum makinesi: başlangıç ekranı, belirme, oynanış, duraklama, bitiş geçişi, bitiş ekranı.</summary>
    [DefaultExecutionOrder(-50)]
    public class OyunYoneticisi : MonoBehaviour
    {
        public static OyunYoneticisi Ornek { get; private set; }
        public OyuncuHareketi oyuncu; public OyuncuEtkilesimi etkilesim; public SpriteRenderer oyuncuCizici, oyuncuGolgesi;
        public OyunDurumu Durum { get; private set; } = OyunDurumu.Baslangic;
        public float Sure { get; private set; }

        /// <summary>Doluysa labirent görsel romanın içinde oynuyor: bitiş paneli çıkmaz, çıkış ana menüye döner.</summary>
        System.Action cikis;
        public void HikayeyeBagla(System.Action cikisEylemi, float sesDuzeyi) { cikis = cikisEylemi; SesYoneticisi.Ornek.genel = sesDuzeyi; Ui.cikisYazisi.text = NoraDili.Dil.T("Q: ana menüye dön"); }
        void Cik() { Time.timeScale = 1; if (cikis != null) cikis(); else Application.Quit(); }

        static ArayuzYoneticisi Ui => ArayuzYoneticisi.Ornek;

        void Awake() { Ornek = this; Time.timeScale = 1; QualitySettings.vSyncCount = 1; }
        void Start() { Gorunurluk(0); Ui.BaslangicGoster(true); StartCoroutine(Ui.Iris(0, 1, .9f, oyuncu.transform)); }

        void Update()
        {
            switch (Durum)
            {
                case OyunDurumu.Baslangic:
                    if (Girdi.Onay) StartCoroutine(Basla()); else if (Girdi.Duraklat) Cik();
                    break;
                case OyunDurumu.Oynanis:
                    Sure += Time.deltaTime; if (Girdi.Duraklat) Duraklat(true); else if (Girdi.Harita || (Girdi.Tik && Ui.harita.KucukUstunde(Girdi.Imlec))) HaritaAc(true);
                    break;
                case OyunDurumu.Harita:
                    if (Girdi.Harita || Girdi.Tik || Girdi.Duraklat || Girdi.Onay) HaritaAc(false);
                    break;
                case OyunDurumu.Duraklama:
                    if (Girdi.Duraklat || Girdi.Onay) Duraklat(false); else if (Girdi.Cik) Cik();
                    break;
                case OyunDurumu.Bitis:
                    if (cikis != null) break;   // hikâye kendisi devam eder
                    if (Girdi.Onay) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); else if (Girdi.Duraklat) Application.Quit();
                    break;
            }
            Ui.harita.Goster(Durum == OyunDurumu.Oynanis || Durum == OyunDurumu.Duraklama);
        }

        void HaritaAc(bool a) { Durum = a ? OyunDurumu.Harita : OyunDurumu.Oynanis; Kontrol(!a); Ui.harita.Ac(a); if (a) { Ui.KontrolleriGizle(); Ui.MesajKapat(); } }
        void Gorunurluk(float a) { oyuncuCizici.color = new Color(1, 1, 1, a); oyuncuGolgesi.color = new Color(1, 1, 1, a); }
        void Kontrol(bool acik) { oyuncu.Acik = acik; etkilesim.Acik = acik; }

        IEnumerator Basla()
        {
            Durum = OyunDurumu.Belirme; Ui.BaslangicGoster(false);
            Vector2 p = oyuncu.transform.position; var e = EfektYoneticisi.Ornek;
            yield return new WaitForSeconds(.35f);
            e.Parilti(p + Vector2.up, 20, 1.1f); for (int i = 0; i < 4; i++) e.Baloncuk(p + Random.insideUnitCircle.normalized * 1.3f + Vector2.up * .8f, i > 0);
            for (float t = 0; t < 1; t += Time.deltaTime * 1.5f) { Gorunurluk(Mathf.Round(t * 6) / 6); yield return null; }
            Gorunurluk(1); Durum = OyunDurumu.Oynanis; Kontrol(true); Ui.KontrolleriGoster(7);
        }

        void Duraklat(bool dur)
        {
            Durum = dur ? OyunDurumu.Duraklama : OyunDurumu.Oynanis; Time.timeScale = dur ? 0 : 1; Kontrol(!dur); Ui.DuraklamaGoster(dur);
        }

        /// <summary>Görsel romanın testi için: oyunu başlatır ve Nora'yı evin kapısına koyar. Oyunda çağrılmaz.</summary>
        public void TestIcinAtla() => StartCoroutine(Atla());
        IEnumerator Atla()
        {
            if (Durum == OyunDurumu.Baslangic) yield return Basla(); yield return new WaitForSeconds(.5f);
            Vector2 ev = FindFirstObjectByType<HedefKapisi>().transform.position; var govde = oyuncu.GetComponent<Rigidbody2D>(); IEnumerator KapiyaGit() { govde.position = ev + Vector2.down * 1.5f; yield return new WaitForSeconds(.5f); oyuncu.HedefeYuru(ev); yield return new WaitForSeconds(1.5f); }
            yield return KapiyaGit(); if (Durum != OyunDurumu.Oynanis || !Ui.mesaj.activeSelf) Debug.LogError("Labirent: görevler bitmeden evin kapısı açıldı"); else Debug.Log("[NoraVN] labirent: kapı görevler bitmeden kapalı kaldı, kalan " + Ui.harita.EvdenOnceKalan); yield return new WaitForSeconds(2.5f);
            govde.position = ev + Vector2.down * 1.5f; yield return new WaitForSeconds(.3f); foreach (var i in FindObjectsByType<IpucuNesnesi>(FindObjectsSortMode.None)) if (i.gorev) i.Etkiles(); var k = FindFirstObjectByType<SembolKapisi>(); foreach (var t in FindObjectsByType<SembolTasi>(FindObjectsSortMode.None)) if (t.sembol == k.dogruSembol) t.Etkiles();
            yield return new WaitForSeconds(.5f); yield return KapiyaGit();
        }

        [TextArea] public string kapaliKapiMetni = "Kapı açılmıyor. Önce haritadaki kırmızı görevleri tamamla.\nKalan görev: ";
        /// <summary>Görevler bitmeden eve varılırsa kapı kapalı kalır, kaç görev kaldığı yazılır.</summary>
        public void HedefeUlasildi(HedefKapisi hedef)
        {
            if (Durum != OyunDurumu.Oynanis) return; int kalan = Ui.harita.EvdenOnceKalan;
            if (kalan > 0) { kapaliUyari = true; SesYoneticisi.Ornek.Carpma(.7f); Ui.MesajGoster(kapaliKapiMetni + kalan, 6); } else StartCoroutine(Bitir(hedef));
        }
        bool kapaliUyari; public void HedeftenUzaklasildi() { if (!kapaliUyari) return; kapaliUyari = false; if (Durum == OyunDurumu.Oynanis) Ui.MesajKapat(); }

        IEnumerator Bitir(HedefKapisi hedef)
        {
            Durum = OyunDurumu.Gecis; Kontrol(false); Ui.MesajKapat(); Ui.KontrolleriGizle(); SesYoneticisi.Ornek.Onay();
            oyuncu.HedefeYuru(hedef.kapiOnu.position); var e = EfektYoneticisi.Ornek;
            for (float t = 0; t < 2.2f; t += .14f)
            {
                Vector2 p = oyuncu.transform.position; e.Parilti(p + Vector2.up, 2, 1.8f);
                if (Random.value < .5f) e.Baloncuk(p + Random.insideUnitCircle * 2, Random.value < .5f);
                yield return new WaitForSeconds(.14f);
            }
            SesYoneticisi.Ornek.EvKapisi();
            yield return Ui.Iris(1, 0, 1.6f, oyuncu.transform);
            if (cikis == null) Ui.BitisGoster(Sure);
            Durum = OyunDurumu.Bitis;
        }
    }
}
