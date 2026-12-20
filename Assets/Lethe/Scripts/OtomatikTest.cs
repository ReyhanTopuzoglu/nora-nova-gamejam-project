using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace LetheGolu
{
    /// <summary>Yalnız "LetheGolu.exe -otomatikTest klasör" ile çalışır. Sanal fare ve klavyeyle bölümü baştan sona oynar, sonucu ve görüntüleri klasöre yazar.</summary>
    public class OtomatikTest : MonoBehaviour
    {
        static string klasor; readonly StringBuilder rapor = new StringBuilder(); int hata, resim, suda, havada; float enYuksek; bool izle;
        LetheYoneticisi Y => LetheYoneticisi.Ornek; HafizaOyunu H => Y.hafiza; NoraHareketi N => Y.nora;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Baslat()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-otomatikTest"); if (i < 0 || i + 1 >= a.Length) return;
            klasor = a[i + 1]; Directory.CreateDirectory(klasor); var g = new GameObject("OtomatikTest"); DontDestroyOnLoad(g); g.AddComponent<OtomatikTest>();
        }
        void OnEnable() => Application.logMessageReceived += Gunluk; void OnDisable() => Application.logMessageReceived -= Gunluk;
        void Gunluk(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error) Bak("Çalışma hatası: " + m, false); }

        void Bak(string ad, bool ok) { rapor.AppendLine((ok ? "[TAMAM] " : "[HATA]  ") + ad); if (!ok) hata++; File.WriteAllText(Path.Combine(klasor, "sonuc.txt"), rapor.ToString()); }
        IEnumerator Resim(string ad) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(klasor, $"{++resim:00}_{ad}.png"), t.EncodeToPNG()); Destroy(t); }
        void Bas(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
        IEnumerator Tikla(Vector2 dunya)
        {
            var p = Girdi.DunyadanEkrana(dunya);
            foreach (bool basili in new[] { false, true, false }) { InputSystem.QueueStateEvent(Mouse.current, basili ? new MouseState { position = p }.WithButton(MouseButton.Left) : new MouseState { position = p }); yield return null; yield return null; }
        }
        IEnumerator Tikla(int no) => Tikla(H.taslar[no].tiklamaAlani.bounds.center);
        int Acik => H.taslar.Count(t => t.SembolAcik);

        /// <summary>Nora havada değilken ayağı hep bir durakta (kıyıda yürürken iki kara durağının arasında) olmalı.</summary>
        void LateUpdate()
        {
            if (!izle || !Y) return; enYuksek = Mathf.Max(enYuksek, N.Yukseklik); if (N.Yukseklik > 0) { havada++; return; }
            Vector2 p = N.transform.position; bool iyi = FindObjectsByType<Durak>(FindObjectsSortMode.None).Any(d => Vector2.Distance(d.Nokta, p) < .35f || d.kara && d.komsular.Any(k => k.kara && Uzaklik(p, d.Nokta, k.Nokta) < .1f)) || Y.Durum == LetheDurumu.Varis; if (!iyi) suda++;
        }
        static float Uzaklik(Vector2 p, Vector2 a, Vector2 b) { float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return Vector2.Distance(p, a + (b - a) * t); }

        static readonly Key[][] Wasd = { new[] { Key.D }, new[] { Key.D, Key.W }, new[] { Key.W }, new[] { Key.W, Key.A }, new[] { Key.A }, new[] { Key.A, Key.S }, new[] { Key.S }, new[] { Key.S, Key.D } };
        static readonly Key[][] Oklar = { new[] { Key.RightArrow }, new[] { Key.RightArrow, Key.UpArrow }, new[] { Key.UpArrow }, new[] { Key.UpArrow, Key.LeftArrow }, new[] { Key.LeftArrow }, new[] { Key.LeftArrow, Key.DownArrow }, new[] { Key.DownArrow }, new[] { Key.DownArrow, Key.RightArrow } };
        IEnumerator Git(Durak h, bool ok)
        {
            int y = Enumerable.Range(0, 8).OrderBy(i => i % 2).First(i => N.bulundugu.Sec(new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4))) == h); Bas((ok ? Oklar : Wasd)[y]);
            for (float t = 0; t < 1 && !N.Hareketli; t += Time.deltaTime) yield return null; Bas(); for (float t = 0; t < 2 && N.Hareketli; t += Time.deltaTime) yield return null; yield return null;
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Application.runInBackground = true; 
            foreach (var d in InputSystem.devices.Where(d => d is Mouse || d is Keyboard).ToArray()) InputSystem.DisableDevice(d);   // o sırada kullanılan gerçek fare teste karışmasın
            InputSystem.AddDevice<Keyboard>("SanalKlavye").MakeCurrent(); InputSystem.AddDevice<Mouse>("SanalFare").MakeCurrent();
            rapor.AppendLine($"Ekran {Screen.width}x{Screen.height}"); yield return new WaitForSeconds(2); Vector2 bas = N.transform.position; izle = true;
            Bak("Başlangıçta Nora kıyıda, taşlarda semboller görünüyor", Y.Durum == LetheDurumu.Bekleme && H.taslar.All(t => t.sembol.color.a > .3f && t.sembol.sprite)); Bak("Sahnede tek karakter var (Nora)", FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None).Length == 1); yield return Resim("baslangic");
            yield return Tikla(new Vector2(15, 3)); yield return new WaitForSeconds(2); Bak("1. Oyun başlayınca 12 sembol birden gösteriliyor", Y.Durum == LetheDurumu.SembolGosterme && Acik == 12); var say = H.taslar.GroupBy(t => t.sembol.sprite).Select(g => g.Count()).ToArray(); Bak("Her sembolden tam iki tane var (6 çift)", say.Length == 6 && say.All(s => s == 2)); yield return Resim("semboller_acik");
            yield return Tikla(0); Bak("Gösterim sırasında tıklama sayılmıyor", H.Mantik.Hamle == 0 && !H.Acik); for (float t = 0; t < 8 && Y.Durum != LetheDurumu.Hafiza; t += Time.deltaTime) yield return null; yield return new WaitForSeconds(.3f);
            Bak("2. Süre bitince bütün semboller kapandı", Y.Durum == LetheDurumu.Hafiza && H.taslar.All(t => t.SembolKapali)); yield return Resim("semboller_kapali");

            int Es(int a) => Enumerable.Range(0, 12).First(b => b != a && H.Mantik.Sembol(b) == H.Mantik.Sembol(a)); int Farkli(int a) => Enumerable.Range(0, 12).First(b => b != a && !H.Mantik.Eslesti(b) && H.Mantik.Sembol(b) != H.Mantik.Sembol(a));
            Bas(Key.D); yield return new WaitForSeconds(.6f); Bas(); yield return null; Bak("Eşleşme bitmeden Nora hareket etmiyor", Vector2.Distance(N.transform.position, bas) < .01f && !N.Acik);
            yield return Tikla(new Vector2(15.5f, 2)); Bak("Suya tıklamak taş açmıyor", Acik == 0);
            yield return Tikla(0); yield return new WaitForSeconds(.3f); Bak("Tıklanan taş açılıyor", Acik == 1 && H.taslar[0].SembolAcik); yield return Tikla(0); yield return new WaitForSeconds(.2f); Bak("Aynı taş iki kez seçilemiyor", H.Mantik.Hamle == 0 && Acik == 1);
            int f = Farkli(0), u = Enumerable.Range(0, 12).First(i => i != 0 && i != f); yield return Tikla(f); yield return new WaitForSeconds(.25f); Bak("Farklı ikinci taş açılıyor", Acik == 2); yield return Resim("yanlis_cift"); yield return Tikla(u); yield return new WaitForSeconds(.2f); Bak("İki taş açıkken üçüncüsü seçilemiyor", !H.taslar[u].SembolAcik && H.Mantik.Hamle == 1);
            yield return new WaitForSeconds(1.2f); Bak("4. Farklı semboller tekrar kapandı", H.taslar[0].SembolKapali && H.taslar[f].SembolKapali && H.Mantik.EslesenCift == 0);
            for (int c = 1, i = 0; i < 12; i++)
            {
                if (H.Mantik.Eslesti(i)) continue; int e = Es(i); yield return Tikla(i); yield return Tikla(e); yield return new WaitForSeconds(.35f); bool acik = H.taslar[i].SembolAcik && H.taslar[e].SembolAcik && H.Mantik.EslesenCift == c;
                if (c == 1) { Bak("3. Aynı semboller eşleşti", acik); yield return new WaitForSeconds(1.3f); Bak("Eşleşen taşlar açık kalıyor", H.taslar[i].SembolAcik && H.taslar[e].SembolAcik); int once = H.Mantik.Hamle; yield return Tikla(i); int g = Farkli(i); yield return Tikla(g); yield return new WaitForSeconds(.3f); Bak("Eşleşmiş taş yeniden seçilemiyor", H.Mantik.Hamle == once); yield return Tikla(Es(g)); yield return new WaitForSeconds(.3f); c++; yield return Resim("eslesme"); }
                else if (!acik) Bak($"{c}. çift eşleşmedi", false); c++;
            }
            Bak($"5. Bütün eşleşmeler tamamlandı ({H.Mantik.EslesenCift}/6)", H.Mantik.Tamamlandi); Bak("Tamamlanınca taşlar tıklanamıyor", !H.Acik && H.taslar.All(t => !t.tiklamaAlani.enabled));
            yield return new WaitForSeconds(2.3f); int yanan = H.taslar.Count(t => t.YolIsigi); Bak($"Taşlar sırayla ışıklanıyor (o anda {yanan}/12)", yanan > 0 && yanan < 12); Bak("Hafıza arayüzü kapandı", !Y.arayuz.PanelAcik); yield return Resim("isiklanma");
            for (float t = 0; t < 8 && Y.Durum != LetheDurumu.Gecis; t += Time.deltaTime) yield return null; yield return new WaitForSeconds(.4f); Bak("6. Bütün taşlar ışıklandı", H.taslar.All(t => t.YolIsigi)); yield return Resim("yol_acik");

            // önce bütün taşlar gezilir (yarısı WASD, yarısı yön tuşları), sonra geçide gidilir
            Durak T(int i) => H.taslar[i].durak; var kenar = N.bulundugu.komsular[0]; yield return Git(kenar, false); Bak("Nora kıyı kenarına yürüdü", N.bulundugu == kenar); yield return Git(kenar.komsular.First(k => k.tas), false); Bak("7. Nora ilk taşa atladı ve tam yerine kondu", N.bulundugu == T(0) && N.AtlamaSayisi == 1 && Vector2.Distance(N.transform.position, T(0).Nokta) < .02f); yield return Resim("ilk_tas");
            var gezi = new[] { 6, 7, 8, 3, 2, 9, 10, 11, 4, 3, 10, 9, 2, 1, 0, 1, 2, 3, 4, 5 }; var gezilen = new HashSet<int> { 0 }; bool hepsi = true;
            for (int i = 0; i < gezi.Length; i++)
            {
                if (i == 7) { StartCoroutine(Git(T(gezi[i]), true)); for (float t = 0; t < 1 && N.Yukseklik < .5f; t += Time.deltaTime) yield return null; yield return Resim("atlama"); while (N.Hareketli) yield return null; Bas(); yield return null; yield return null; }
                else yield return Git(T(gezi[i]), i % 2 == 0); if (N.bulundugu != T(gezi[i]) || Vector2.Distance(N.transform.position, T(gezi[i]).Nokta) > .02f) { hepsi = false; Bak($"{gezi[i]} numaralı taşa gidilemedi", false); break; } gezilen.Add(gezi[i]);
            }
            Bak($"12 taşın hepsine atlandı ({gezilen.Count}/12, {N.AtlamaSayisi} atlayış)", hepsi && gezilen.Count == 12); yield return Resim("son_tas");
            Bas(Key.S, Key.A); yield return null; Bas(); while (N.Hareketli) yield return null; while (N.bulundugu != T(5)) yield return Git(T(5), false);
            yield return Git(T(5).komsular.First(k => k.kara), false); for (float t = 0; t < 2 && Y.Durum != LetheDurumu.Varis; t += Time.deltaTime) yield return null; Bak("Geçidin tetiği Nora'yı algıladı", Y.Durum == LetheDurumu.Varis); yield return new WaitForSeconds(1.6f); var onu = FindFirstObjectByType<HedefGecidi>().gecitOnu;
            Bak("8. Nora karşı kıyıda, geçidin önünde durdu", N.bulundugu == onu && Vector2.Distance(N.transform.position, onu.Nokta) < .02f && !N.Acik); yield return Resim("gecit"); Bak($"Hareket boyunca suya basma yok ({suda} kare), {havada} karede atlayış, en yüksek {enYuksek * 16:0} piksel", suda == 0 && havada > 0); izle = false; string beklenen = Y.gecis.sonrakiSahne;
            for (float t = 0; t < 8 && SceneManager.GetActiveScene().name != beklenen; t += Time.deltaTime) yield return null; yield return new WaitForSeconds(.5f); Bak($"9. Sonraki sahneye geçildi ({SceneManager.GetActiveScene().name})", SceneManager.GetActiveScene().name == beklenen); yield return Resim("sonraki_sahne");
            Bas(Key.E); yield return null; yield return null; Bas(); yield return new WaitForSeconds(2); Bak("Yeniden oynayınca bölüm baştan başlıyor", Y && Y.Durum == LetheDurumu.Bekleme); Bak(hata == 0 ? "BÜTÜN TEST GEÇTİ" : $"{hata} hata", hata == 0); Application.Quit(hata == 0 ? 0 : 1);
        }
    }
}
