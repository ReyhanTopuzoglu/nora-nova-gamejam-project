using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LumiLabirent
{
    /// <summary>
    /// Yalnızca "LumiLabirent.exe -otomatikTest klasör" ile çalışır. Sanal klavye tuşlarıyla oyunu baştan sona oynar,
    /// duvarlardan geçilemediğini ve mekanikleri denetler, sonuç ile ekran görüntülerini klasöre yazar.
    /// </summary>
    public class OtomatikTest : MonoBehaviour
    {
        static string klasor;
        readonly StringBuilder rapor = new StringBuilder(); HaritaVerisi h; string acik = ""; int hata, resim; float enDerin; int kareSayisi; float yavasKare, enUzunTakilma, enSes; readonly float[] ornek = new float[256]; int Ses(string ad) => SesYoneticisi.Ornek.Calinan.TryGetValue(ad, out int n) ? n : 0;
        OyunYoneticisi O => OyunYoneticisi.Ornek; Vector2 Nora => O.oyuncu.transform.position;

        /// <summary>Test çalışıyor (görsel romandaki köprü araya girmesin diye).</summary>
        public static bool Calisiyor => klasor != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Baslat()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-otomatikTest"); if (i < 0 || i + 1 >= a.Length) return;
            klasor = a[i + 1]; Directory.CreateDirectory(klasor); var g = new GameObject("OtomatikTest"); DontDestroyOnLoad(g); g.AddComponent<OtomatikTest>();
        }

        void Bak(string ad, bool ok) { rapor.AppendLine((ok ? "[TAMAM] " : "[HATA]  ") + ad); if (!ok) hata++; File.WriteAllText(Path.Combine(klasor, "sonuc.txt"), rapor.ToString()); }
        void Bas(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
        IEnumerator Dokun(Key k) { Bas(k); yield return null; yield return null; Bas(); yield return null; yield return null; }
        IEnumerator Resim(string ad) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(klasor, $"{++resim:00}_{ad}.png"), t.EncodeToPNG()); Destroy(t); }

        void FixedUpdate()
        {
            if (!O || O.Durum != OyunDurumu.Oynanis) return;
            var kol = O.oyuncu.GetComponent<Collider2D>(); var f = new ContactFilter2D(); f.SetLayerMask(LayerMask.GetMask("Duvar")); var l = new List<Collider2D>(); kol.Overlap(f, l);
            foreach (var c in l) { var d = kol.Distance(c); if (d.isOverlapped) enDerin = Mathf.Max(enDerin, -d.distance); }
        }
        void Update() { if (!O || Time.timeSinceLevelLoad < 3) return; if (Time.frameCount % 5 == 0) { AudioListener.GetOutputData(ornek, 0); enSes = Mathf.Max(enSes, ornek.Max(Mathf.Abs)); } kareSayisi++; if (Time.unscaledDeltaTime > 1 / 40f) yavasKare++; enUzunTakilma = Mathf.Max(enUzunTakilma, Time.unscaledDeltaTime); }

        /// <summary>Tuşlarla hedefe yürür. okTuslari: WASD yerine yön tuşları.</summary>
        IEnumerator Git(Vector2 hedef, string ad, bool okTuslari = false)
        {
            var yol = HaritaDogrulayici.YolBul(h, Nora + Vector2.up * .2f, hedef, acik); if (yol.Count == 0) { Bak($"{ad}: yol bulunamadı", false); yield break; }
            yol.Add(hedef); float son = Time.time;
            for (int i = 0; i < yol.Count && O.Durum == OyunDurumu.Oynanis;)
            {
                var d = yol[i] - Vector2.up * .2f - Nora; if (i == yol.Count - 1) d += Vector2.up * .2f;
                if (d.magnitude < .3f) { i++; son = Time.time; continue; }
                if (Time.time - son > 2.5f) { if (i == yol.Count - 1) break; Bak($"{ad}: {Nora} konumunda takıldı (hedef {yol[i]})", false); break; }
                var k = new List<Key>();
                if (d.x > .12f) k.Add(okTuslari ? Key.RightArrow : Key.D); if (d.x < -.12f) k.Add(okTuslari ? Key.LeftArrow : Key.A);
                if (d.y > .12f) k.Add(okTuslari ? Key.UpArrow : Key.W); if (d.y < -.12f) k.Add(okTuslari ? Key.DownArrow : Key.S);
                Bas(k.ToArray()); yield return null;
            }
            Bas(); yield return null; yield return null;
            if (O.Durum == OyunDurumu.Oynanis) Bak($"{ad}: ulaşıldı", Vector2.Distance(Nora, hedef) < 1.6f);
        }
        IEnumerator It(Key k, float sn) { Bas(k); yield return new WaitForSeconds(sn); Bas(); yield return null; yield return null; }
        bool MesajVar(string m = null) => ArayuzYoneticisi.Ornek.mesaj.activeSelf && (m == null || ArayuzYoneticisi.Ornek.mesajMetni.text == m);

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Application.runInBackground = true; if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            bool hikaye = Environment.GetCommandLineArgs().Contains("-noraDeneme"); AudioListener.volume = .05f; while (!O) yield return null;   // görsel romanda labirentin açılmasını bekler
            h = HaritaVerisi.Oku(Resources.Load<TextAsset>("harita").text); yield return new WaitForSecondsRealtime(2.5f);
            Bak("Başlangıç ekranı açık", O.Durum == OyunDurumu.Baslangic && ArayuzYoneticisi.Ornek.baslangic.activeSelf); yield return Resim("baslangic");
            yield return Dokun(Key.E); yield return new WaitForSeconds(.8f); yield return Resim("belirme"); yield return new WaitForSeconds(1.2f); Bak("Oyun başladı", O.Durum == OyunDurumu.Oynanis); yield return Resim("ilk_kare");
            yield return Dokun(Key.Escape); Bak("Esc duraklatıyor", O.Durum == OyunDurumu.Duraklama); yield return Resim("duraklama"); yield return Dokun(Key.Escape); Bak("Esc devam ettiriyor", O.Durum == OyunDurumu.Oynanis);
            if (Environment.GetCommandLineArgs().Contains("-cikisDenemesi"))   // yalnız görsel romanda: Esc, Q ana menüye döner mi
            {
                yield return Dokun(Key.Escape); yield return Resim("hikaye_duraklama"); yield return Dokun(Key.Q); yield return new WaitForSecondsRealtime(2); var sahne = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                Bak($"Q ana menüye döndürüyor ({sahne})", !O && sahne == "VN_AnaMenu" && Time.timeScale == 1); yield return Resim("ana_menu"); Application.Quit(); yield break;
            }
            yield return It(Key.A, .8f); yield return It(Key.S, 1.2f); Bak($"Ayak sesi geliyor ({Ses("adim")})", Ses("adim") >= 3); Bak($"Duvara çarpınca ses bir kez geliyor ({Ses("carpma")})", Ses("carpma") is >= 1 and <= 2);
            int ad0 = Ses("adim"); yield return It(Key.S, 1f); Bak($"Duvara dayanınca ayak sesi kesiliyor ({Ses("adim") - ad0})", Ses("adim") - ad0 <= 1);
            var hp = ArayuzYoneticisi.Ornek.harita; Bak($"Haritada 5 görev kırmızı ({hp.KalanGorev})", hp.KalanGorev == 5 && hp.kucukPanel.gameObject.activeSelf && !hp.Acik);
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>(); var kose = new Vector3[4]; hp.kucukPanel.GetWorldCorners(kose); IEnumerator Tikla(Vector2 p)
            {
                for (int d = 0; d < 8; d++)   // gerçek fare o anda oynarsa imleç kayar; öyleyse yeniden tıkla
                {
                    InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = p }.WithButton(MouseButton.Left)); yield return null; bool yerinde = Vector2.Distance(Girdi.Imlec, p) < 3; yield return null;
                    InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = p }); yield return null; yield return null; if (yerinde) yield break; rapor.AppendLine("   gerçek fare oynadı, tıklama yinelendi");
                }
            }
            yield return Tikla(new Vector2(Screen.width * .4f, Screen.height * .4f)); Bak("Harita dışına tıklamak haritayı açmıyor", !hp.Acik);
            yield return Tikla((kose[0] + kose[2]) / 2); Bak("Küçük haritaya tıklayınca büyüyor", hp.Acik && O.Durum == OyunDurumu.Harita); yield return Resim("harita_buyuk"); var once = Nora; yield return It(Key.W, .4f); Bak("Harita açıkken Nora yürümüyor", Vector2.Distance(once, Nora) < .05f);
            yield return Dokun(Key.M); Bak("M haritayı kapatıyor", !hp.Acik && O.Durum == OyunDurumu.Oynanis); yield return Dokun(Key.M); Bak("M haritayı açıyor", hp.Acik); yield return Dokun(Key.Escape); Bak("Esc haritayı kapatıyor", !hp.Acik && O.Durum == OyunDurumu.Oynanis); Bak("Başlangıç yolunda duvarlar tutuyor", h.Yol(Mathf.FloorToInt(Nora.x), Mathf.FloorToInt(Nora.y + .1f)));
            if (Environment.GetCommandLineArgs().Contains("-hizli")) Time.timeScale = 2;

            var geciler = FindObjectsByType<CicekliGecit>(FindObjectsSortMode.None).ToDictionary(g => g.name[g.name.Length - 1]); var kapi = FindFirstObjectByType<SembolKapisi>(); var taslar = FindObjectsByType<SembolTasi>(FindObjectsSortMode.None); var ipucu = FindObjectsByType<IpucuNesnesi>(FindObjectsSortMode.None);
            IEnumerator Incele(IpucuNesnesi n)
            {
                yield return Git((Vector2)n.transform.position + Vector2.down * .8f, n.name); yield return It(Key.W, .25f); yield return new WaitForSeconds(.2f);
                Bak($"{n.name}: E işareti görünüyor", O.etkilesim.Yakin == n && O.etkilesim.isaret.enabled); yield return Resim("isaret_" + n.name); yield return Dokun(Key.E); Bak($"{n.name}: ipucu okundu", MesajVar(n.metin)); yield return new WaitForSeconds(.3f); yield return Resim("ipucu_" + n.name);
            }
            IEnumerator Gecit(char c)
            {
                var g = geciler[c]; Vector2 alt = g.transform.position; yield return Git(alt + Vector2.down * 1.5f, "Geçit " + c); yield return It(Key.W, 1f);
                Bak($"Geçit {c} kapalıyken geçilmiyor", Nora.y < alt.y + .1f); Bak($"Geçit {c}: E işareti var", O.etkilesim.Yakin == g); yield return Resim($"gecit_{c}_kapali");
                yield return Dokun(Key.E); yield return new WaitForSeconds(.5f); yield return Resim($"gecit_{c}_aciliyor"); yield return new WaitForSeconds(1.1f); Bak($"Geçit {c} açıldı", g.Acildi && !g.engel.enabled); acik += c;
                yield return Resim($"gecit_{c}_acik"); yield return Git(alt + Vector2.up * 3, $"Geçit {c} içinden geçiş"); Bak($"Geçit {c}: öbür tarafa geçildi", Nora.y > alt.y + 1.8f); yield return Resim($"gecit_{c}_gecildi");
            }
            yield return Incele(ipucu.First(i => i.name == "bank1")); yield return Gecit('b'); yield return Resim("gizli_oda");
            yield return Gecit('a'); yield return Incele(ipucu.First(i => i.name == "kure"));
            Vector2 kp = kapi.transform.position;
            foreach (var s in new[] { Sembol.Ay, Sembol.Yildiz })
            {
                var t = taslar.First(x => x.sembol == s); yield return Git((Vector2)t.transform.position + Vector2.down, s.ToString(), true); yield return new WaitForSeconds(.2f); if (s == Sembol.Ay) yield return Resim("sembol_taslari");
                yield return Dokun(Key.E); Bak($"Yanlış sembol ({s}) duvarı açmıyor", !kapi.Acildi && MesajVar(kapi.yanlisMetni)); yield return new WaitForSeconds(.25f); yield return Resim("yanlis_" + s); yield return new WaitForSeconds(1);
            }
            yield return Git(kp + Vector2.down, "Kapı önü"); yield return It(Key.W, 1); Bak("Sembol kapısı kapalıyken geçilmiyor", Nora.y < kp.y + .1f);
            var dogru = taslar.First(x => x.sembol == kapi.dogruSembol); yield return Git((Vector2)dogru.transform.position + Vector2.down, "Doğru sembol"); yield return new WaitForSeconds(.2f); yield return Dokun(Key.E); Bak("Doğru sembol kapıyı açtı", kapi.Acildi);
            yield return new WaitForSeconds(1.5f); yield return Resim("kapi_aciliyor"); yield return new WaitForSeconds(1.6f); Bak("Kapının çarpışması kalktı", kapi.GecisAcik); yield return Resim("kapi_acik"); yield return Dokun(Key.M); yield return Resim("harita_sonra"); Bak($"Yapılan görevler haritadan kalktı ({hp.KalanGorev})", hp.KalanGorev == 2); yield return Dokun(Key.M); acik += HaritaVerisi.KapiHarfi;
            yield return Git(kp + Vector2.up * 3, "Kapıdan geçiş"); Bak("Kapının öbür tarafına geçildi", Nora.y > kp.y + 1.8f);
            yield return Gecit('c'); yield return Git(new Vector2(h.hedefX, h.hedefY), "Hedef"); yield return new WaitForSeconds(.4f); Bak($"Bir görev eksikken evin kapısı açılmıyor, uyarı var ({hp.EvdenOnceKalan})", O.Durum == OyunDurumu.Oynanis && hp.EvdenOnceKalan == 1 && ArayuzYoneticisi.Ornek.mesaj.activeSelf); yield return Resim("kapali_ev"); yield return It(Key.S, .8f); Bak("Kapıdan uzaklaşınca uyarı kapanıyor", !ArayuzYoneticisi.Ornek.mesaj.activeSelf);
            yield return Incele(ipucu.First(i => i.name == "heykel_melek")); Bak("Bütün görevler bitti", hp.EvdenOnceKalan == 0); yield return Git(new Vector2(h.hedefX, h.hedefY), "Hedef"); yield return null; Bak("Hedef geçişi başladı", O.Durum == OyunDurumu.Gecis); Bak($"Görev onay sesleri: 3 ipucu, sembol, varış ({Ses("onay")})", Ses("onay") == 5); Bak($"Geçit ve kapı açılma sesleri ({Ses("cicek")}, {Ses("taskapi")})", Ses("cicek") == 3 && Ses("taskapi") == 1); Bak($"Haritada görev kalmadı ({hp.KalanGorev})", hp.KalanGorev == 0); yield return new WaitForSeconds(1.2f); yield return Resim("hedef"); yield return new WaitForSeconds(1.8f); yield return Resim("gecis");
            if (hikaye) { while (O) yield return null; Sonuc(); Bak("Labirent kapandı, hikâye sürüyor", true); yield break; }
            for (float t = 0; t < 8 && O.Durum != OyunDurumu.Bitis; t += Time.deltaTime) yield return null; yield return new WaitForSeconds(.3f); Bak("Bitiş ekranı geldi", O.Durum == OyunDurumu.Bitis && ArayuzYoneticisi.Ornek.bitis.activeSelf); yield return Resim("bitis");
            yield return Dokun(Key.Enter); yield return new WaitForSecondsRealtime(2f); Bak("Yeniden oynama başlangıca döndü", O.Durum == OyunDurumu.Baslangic && !FindFirstObjectByType<SembolKapisi>().Acildi);
            Sonuc(); Application.Quit(hata == 0 ? 0 : 1);
        }

        void Sonuc()
        {
            Bak($"Ses çıkışı var (tepe {enSes:0.0000})", enSes > 0); Bak($"Duvara girme payı en çok {enDerin:0.000} döşeme", enDerin < .06f); rapor.AppendLine($"Kare: {kareSayisi}, 40 FPS altı kare: {yavasKare}, en uzun kare: {enUzunTakilma * 1000:0} ms"); Bak(hata == 0 ? "BÜTÜN TEST GEÇTİ" : $"{hata} hata", hata == 0);
        }
    }
}
