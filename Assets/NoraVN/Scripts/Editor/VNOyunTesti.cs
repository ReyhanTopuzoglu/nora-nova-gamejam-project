using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LetheGolu;
using NoraDili;
using Object = UnityEngine.Object;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Oyunu Play Mode'da ana menüden bölüm sonuna kadar oynar. Düğmelere ekran koordinatından ışın göndererek basar; üstü örtülü düğme testi düşürür.
    /// Kayıtlar ayrı bir klasöre yazılır, gerçek kayda dokunmaz.
    /// </summary>
    [InitializeOnLoad]
    public static class VNOyunTesti
    {
        const string Anahtar = "NoraVN.Test"; static string Cikti => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Nora-vn-cikti"));
        static readonly StringBuilder rapor = new StringBuilder(); static readonly List<string> konsol = new List<string>(); static readonly Stack<IEnumerator> is_ = new Stack<IEnumerator>(); static int hata, gecen; static double bas, bekle; static RenderTexture rt;
        static VNOyunTesti() { if (SessionState.GetBool(Anahtar, false)) Bagla(); }

        public static void RunCommandLine()
        {
            string k = Path.Combine(Cikti, "test-kayit"); if (Directory.Exists(k)) Directory.Delete(k, true); Directory.CreateDirectory(k); DilYaz(k);
            SessionState.SetBool(Anahtar, true); EditorUtility.audioMasterMute = true; EditorSceneManager.OpenScene(VNYol.Menu); Bagla(); EditorApplication.EnterPlaymode();
        }
        /// <summary>Yalnızca iki mektubu dener: kuş ve yarım mektup, sonra kabullenmenin ardından kuş ve tamamlanan mektup (kısa test).</summary>
        /// <summary>Yalnızca köprüdeki ikinci seçeneği dener: sise seslenir, cesaret artar, hikâye cinle sürer (kısa test).</summary>
        public static void RunKopru() { SessionState.SetBool(Anahtar + ".Kopru", true); Kisa("02_KirikKopru"); }
        static IEnumerator YalnizKopru()
        {
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; yield return Bas("Arka/Dugme_1"); yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<DialogueManager>().IsOpen, "köprü"); var st = Bul<StoryManager>(); var gm = GameManager.Instance;
            yield return DugumGec("02"); var ch = Bul<ChoiceManager>(); yield return Bekle(() => ch.IsOpen, "seçenekler"); int p0 = gm.Stats.Total(gm.Config); yield return .5f; yield return Foto("kopru_secenekler"); Kontrol("köprüde iki seçenek var", ch.Count == 2);
            yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[1], "sise seslen"); yield return Bekle(() => st.Node.id == "02c_SiseSeslen" && Bul<DialogueManager>().IsOpen, "sise seslenmenin sonucu"); yield return Bekle(() => !Bul<DialogueManager>().IsTyping, "yazının bitmesi", 15); yield return Foto("kopru_sis");
            Kontrol($"sonuç satırı ve puan doğru (+{gm.Stats.Total(gm.Config) - p0})", Bul<DialogueManager>().FullText == Dil.T(VNKopru.Sonuc) && gm.Stats.Total(gm.Config) == p0 + 1); yield return SatirGec(); yield return Bekle(() => st.Node.id.StartsWith("03"), "3. düğüm"); Kontrol("ardından cin geliyor", st.Node.id.StartsWith("03"));
            yield return .5f; yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_1"); yield return .4f; yield return Foto("puan_aciklamalari"); var pn = Ad("PuanPaneli").GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList(); Kontrol("puanlar ekranında üç açıklama var, yer tutucu yok", gm.Config.stats.All(o => pn.Contains(Dil.T(o.description))) && !pn.Any(t => t.Contains("Yer tutucu")));
        }
        public static void RunMektup() { SessionState.SetBool(Anahtar + ".Mektup", true); Kisa("07a_KusGelir"); }
        static IEnumerator YalnizMektup()
        {
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; yield return Bas("Arka/Dugme_1"); yield return MektupYolu("07a", "09a"); yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_3"); yield return Bas("OnayPenceresi/Pencere/Evet"); yield return Bekle(() => Bul<MainMenu>(), "ana menüye dönüş"); yield return .5f;
            GameManager.Instance.Save.LoadProgress(); var k = GameManager.Instance.Save.Current; k.nodeId = "12_MektubunKalani"; k.lineIndex = 0; GameManager.Instance.SaveGame(); yield return Bas("Arka/Dugme_1"); yield return MektupYolu("12", "14");
        }
        static IEnumerator MektupYolu(string ilk, string son)
        {
            yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<StoryManager>().Node.id.StartsWith(ilk), "hikâye"); var st = Bul<StoryManager>(); var cu = Bul<CutscenePlayer>(); double sinir = EditorApplication.timeSinceStartup + 240;
            while (!st.Node.id.StartsWith(son) && EditorApplication.timeSinceStartup < sinir) { string no = st.Node.id.Split('_')[0]; if (cu.IsPlaying) yield return Sahne(cu, st.Node, no); else if (Bul<DialogueManager>().IsOpen) yield return SatirGec(); yield return null; } Kontrol($"mektuptan sonra hikâye sürüyor ({st.Node.id})", st.Node.id.StartsWith(son));
        }
        /// <summary>Mektup ekranındaki okunan yazılar: ilk gelişte yalnızca ilk metin, sonda ilk metin yerinde ve altında devamı.</summary>
        static void MektupMetni(string no)
        {
            var y = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t.name is "FirstMessage" or "TamamlananMesaj").OrderByDescending(t => t.transform.position.y).ToList(); string ilk = Dil.T(VNMektupCin.IlkMetin), devam = string.Join("\n", VNMektupCin.SonMetin.Select(Dil.T));
            if (no == "07") Kontrol("ilk mektupta yalnızca ilk metin var", y.Count == 1 && y[0].text == ilk); else Kontrol("son mektupta ilk metin duruyor, altında devamı tamamlandı", y.Count == 2 && y[0].text == ilk && y[1].text == devam);
            foreach (var t in y) { t.ForceMeshUpdate(); Kontrol($"mektup yazısı yerine sığıyor ({t.name}: {t.textBounds.size.y:F2}/{t.rectTransform.rect.height:F2}, {t.textInfo.lineCount} satır)", t.textBounds.size.y <= t.rectTransform.rect.height + .02f); }
        }
        /// <summary>Yalnızca mezarlığı dener (kısa test).</summary>
        public static void RunMezar() { SessionState.SetBool(Anahtar + ".Mezar", true); Kisa("16_Mezarlik"); }
        static IEnumerator YalnizMezar() { yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; yield return Bas("Arka/Dugme_1"); yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node, "devam et"); yield return MezarSenaryosu(); yield return Bekle(() => Ad("BolumSonu") && Ad("BolumSonu").activeSelf, "bölüm sonu"); Kontrol("mezarlıktan sonra bölüm sonu açılıyor", Ad("BolumSonu").activeSelf); FinalYazisi(); yield return .5f; yield return Foto("final_cesaret");
            var gm = GameManager.Instance; var ui = Bul<UIManager>(); var goster = typeof(UIManager).GetMethod("ShowEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var (ad, c, s, h, son) in new[] { ("Cesaret", 4, 2, 2, "ozellik1"), ("Hafiza", 3, 2, 3, "ozellik3"), ("Cesaret", 3, 2, 3, "ozellik1"), ("Sefkat", 3, 4, 3, "ozellik3") })
            {
                gm.Stats.ResetAll(gm.Config); foreach (var o in gm.Config.stats) gm.Stats.Add(o, o.name == "Cesaret" ? c : o.name == "Sefkat" ? s : h); gm.Save.Current.lastChoiceStat = son; goster.Invoke(ui, null); yield return .3f;
                var y = Ad("BolumSonu/Pencere/Mesaj").GetComponent<TMP_Text>(); y.ForceMeshUpdate(); Kontrol($"cesaret {c}, şefkat {s}, hafıza {h}, son seçim {son}: {y.text}", y.text == Dil.T(gm.Config.stats.Single(o => o.name == ad).endingText) && !y.isTextOverflowing); yield return Foto("final_" + ad + c + s + h + son[^1]);
            }
        }
        static void FinalYazisi() { var gm = GameManager.Instance; var y = Ad("BolumSonu/Pencere/Mesaj").GetComponent<TMP_Text>(); var s = gm.Stats.Highest(gm.Config, gm.Save.Current.lastChoiceStat); Kontrol($"final yazısı en yüksek özellikten ({string.Join(", ", gm.Config.stats.Select(o => o.name + " " + gm.Stats.Get(o)))}): {y.text}", !string.IsNullOrEmpty(s.endingText) && y.text == Dil.T(s.endingText) && gm.Config.stats.All(o => gm.Stats.Get(o) <= gm.Stats.Get(s))); }
        /// <summary>Yalnızca 3B evi dener: evin başındaki bir kayıttan Devam Et ile girer (kısa test).</summary>
        public static void RunEv()
        {
            SessionState.SetBool(Anahtar + ".Ev", true); Kisa("00a0_NoraEvi3B");
        }
        /// <summary>"-dil en" verilirse oyun o dilde açılır; testin kendisi aynıdır.</summary>
        static void DilYaz(string klasor) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dil"); if (i >= 0 && i + 1 < a.Length) File.WriteAllText(Path.Combine(klasor, "ayarlar.json"), JsonUtility.ToJson(new SettingsData { language = a[i + 1] })); }
        static readonly HashSet<string> cevrilmemis = new HashSet<string>(), tasanlar = new HashSet<string>(); static double sonTarama; static int taranan;
        /// <summary>Ekranda görünen her yazıya bakar: İngilizcede Türkçe kalan var mı, kutusundan taşan var mı.</summary>
        static void Tara()
        {
            if (EditorApplication.timeSinceStartup - sonTarama < .4) return; sonTarama = EditorApplication.timeSinceStartup;
            void Bak(Component c, string m, Vector2 ister, bool sarar) 
            {
                if (string.IsNullOrWhiteSpace(m)) return; taranan++; string yol = c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name;
                if (Dil.Kod != Dil.KaynakDil && m != "Türkçe" && m != "Language / Dil" && (m.IndexOfAny("çğıöşüÇĞİÖŞÜ".ToCharArray()) >= 0 || (Dil.Var(m) && Dil.T(m) != m))) cevrilmemis.Add(yol + ": " + m);
                if (c.transform is RectTransform r && c.transform.parent is RectTransform u) { float w = Mathf.Max(r.rect.width, u.rect.width), h = Mathf.Max(r.rect.height, u.rect.height); if (ister.y > h + 3 || (!sarar && ister.x > w + 3)) tasanlar.Add($"{yol} ({ister.x:F0}x{ister.y:F0} / {w:F0}x{h:F0}): {m}"); }
            }
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) if (t.isActiveAndEnabled) { bool sar = t.textWrappingMode != TextWrappingModes.NoWrap; var q = t.enableAutoSizing ? new Vector2(t.preferredWidth * t.fontSizeMin / t.fontSizeMax, 0) : sar ? new Vector2(0, t.GetPreferredValues(t.text, t.rectTransform.rect.width, 0).y) : new Vector2(t.preferredWidth, 0); Bak(t, t.text, q, sar); }
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (t.isActiveAndEnabled) Bak(t, t.text, new Vector2(t.preferredWidth, t.preferredHeight), t.horizontalOverflow == HorizontalWrapMode.Wrap);
        }
        static void DilSonucu()
        {
            MuzikSonucu();
            foreach (var m in Dil.Eksikler) cevrilmemis.Add("çevirisi yok: " + m); Kontrol($"dil {Dil.Kod}: ekranda çevrilmemiş yazı yok ({cevrilmemis.Count}; {taranan} yazı bakıldı)", cevrilmemis.Count == 0); foreach (var x in cevrilmemis) rapor.AppendLine("   " + x.Replace("\n", " / "));
            Kontrol($"kutusundan taşan yazı yok ({tasanlar.Count})", tasanlar.Count == 0); foreach (var x in tasanlar) rapor.AppendLine("   " + x.Replace("\n", " / "));
        }
        /// <summary>Karakter kartları: sekiz kart tek tek gerçek tıklamayla açılır ve kapanır.</summary>
        static IEnumerator Kartlar(string yer)
        {
            yield return Bekle(() => Bul<ProfilePanel>() && !Bul<ProfilePanel>().Moving, "kart sayfası"); var pp = Bul<ProfilePanel>(); string[] sira = { "Nora", "Nova", "Tavsan", "Isimsiz", "KopruBekcisi", "Kus", "Anne", "Baba" };
            var gorunen = pp.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Kart_")).Select(b => b.name.Substring(5)).ToList(); Kontrol($"{yer}: sekiz kart sırasıyla görünüyor ({string.Join(", ", gorunen)})", gorunen.SequenceEqual(sira)); yield return Foto($"kartlar_{yer}");
            foreach (var id in sira)
            {
                var c = GameManager.Instance.Config.characters.First(x => x.id == id); yield return Bas(pp.CardButton(c), id + " kartı"); yield return Bekle(() => !pp.Moving, "kartın açılması", 4); bool acik = pp.Current == c; if (yer == "oyun") yield return Foto("kart_" + id);
                var k = (RectTransform)Ad("KartPaneli/AcikKart/Kart").transform; var kose = new Vector3[4]; k.GetWorldCorners(kose); var tuval = (RectTransform)k.GetComponentInParent<Canvas>().rootCanvas.transform; bool sigar = kose.All(x => tuval.rect.Contains((Vector2)tuval.InverseTransformPoint(x)));
                yield return Bas("KartPaneli/AcikKart/Kart/Kapat"); yield return Bekle(() => !pp.Moving, "kartın kapanması", 4); Kontrol($"{yer}: {id} kartı açılıyor, ekrana sığıyor, kapanıyor", acik && sigar && !pp.Current && pp.gameObject.activeSelf);
            }
            yield return Bas("KartPaneli/Pencere/Kapat"); yield return Bekle(() => !Bul<ProfilePanel>(), "kart sayfasının kapanması", 4);
        }
        static IEnumerator DilDegistir(string kod) { yield return Bas(Bul<SettingsPanel>().LanguageButton(kod), "dil düğmesi " + kod); yield return .1f; }
        static string KayitliDil() => JsonUtility.FromJson<SettingsData>(File.ReadAllText(Path.Combine(SaveManager.Folder, "ayarlar.json"))).language;
        static void Kisa(string dugum)
        {
            string k = Path.Combine(Cikti, "test-kayit"); if (Directory.Exists(k)) Directory.Delete(k, true); Directory.CreateDirectory(k); File.WriteAllText(Path.Combine(k, "kayit.json"), JsonUtility.ToJson(new SaveData { chapterId = "bolum01", nodeId = dugum })); DilYaz(k);
            SessionState.SetBool(Anahtar, true); EditorUtility.audioMasterMute = true; EditorSceneManager.OpenScene(VNYol.Menu); Bagla(); EditorApplication.EnterPlaymode();
        }
        /// <summary>Yalnızca karakter kartlarını dener ve hareketli kartın tanıtım karelerini yazar (kısa test).</summary>
        /// <summary>Yalnızca yanan evi dener: 10 saniyelik nefes süresi, evden çıkış, ardından Nora'nın cümlesi, anlatıcı ve hikâyenin sürmesi (kısa test).</summary>
        public static void RunYangin() { SessionState.SetBool(Anahtar + ".Yangin", true); Kisa("11e_YananEv"); }
        static IEnumerator YalnizYangin()
        {
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; yield return Bas("Arka/Dugme_1"); var olcum = Type.GetType("Nora.YananEv.NefesSuresi, Assembly-CSharp")?.GetField("SonOlcum"); olcum?.SetValue(null, -1f);   // 3B sahne bu derlemeyi görmez, ölçüm yansımayla okunur
            yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<StoryManager>().Node.id.StartsWith("11e"), "yanan ev"); var st = Bul<StoryManager>(); var cu = Bul<CutscenePlayer>(); var d = Bul<DialogueManager>(); var satirlar = new List<string>(); double sinir = EditorApplication.timeSinceStartup + 200; bool sahne = false;
            while (!st.Node.id.StartsWith("13") && EditorApplication.timeSinceStartup < sinir)
            {
                if (cu.IsPlaying) { sahne = true; yield return Sahne(cu, st.Node, "11e"); }
                else if (d.IsOpen) { yield return Bekle(() => !d.IsTyping, "yazının bitmesi", 15); string m = d.FullText; if (satirlar.Count == 0 || satirlar[^1] != m) { satirlar.Add(m); yield return Foto("yangin_satir_" + satirlar.Count); } yield return SatirGec(); }
                yield return null;
            }
            float s = olcum != null ? (float)olcum.GetValue(null) : -1; Kontrol($"yanan evde nefes süresi 10 sn ({s:F2} sn)", sahne && Mathf.Abs(s - 10) < .1f);
            var tikler = Type.GetType("Nora.YananEv.NefesSuresi, Assembly-CSharp")?.GetField("SonTikler")?.GetValue(null) as List<float> ?? new List<float>(); var ara = tikler.Zip(tikler.Skip(1), (x, y) => y - x).ToList();
            Kontrol($"tik tak çalıyor ve gittikçe hızlanıyor ({tikler.Count} vuruş, aralıklar {string.Join(" ", ara.Select(x => x.ToString("F2")))}; son vuruş {tikler.LastOrDefault():F2} sn)", ara.Count > 10 && ara[0] > .9f && ara[^1] < .35f && ara.Zip(ara.Skip(1), (x, y) => y < x + .06f).All(x => x) && tikler[^1] < 10.05f);
            string[] beklenen = { VNNefes.IcSes, VNNefes.Yigildi, VNNefes.Bayildi, "Nora artık o günü hatırlıyordu." }; beklenen = beklenen.Select(Dil.T).ToArray();
            Kontrol($"evden çıkınca sırayla Nora'nın cümlesi, anlatıcı ve eski satır ({string.Join(" | ", satirlar)})", satirlar.SequenceEqual(beklenen));
            Kontrol($"yanan evden sonra hikâye sürüyor ({st.Node.id})", st.Node.id.StartsWith("13"));
        }
        public static void RunKart() { SessionState.SetBool(Anahtar + ".Kart", true); Kisa("01"); }
        static IEnumerator YalnizKart()
        {
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f;
            {   // giriş ekranının hareketli katmanı: kareleri yazılır (menu-kareler)
                string d = Path.Combine(Cikti, "menu-kareler"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); var mc = Bul<MenuCanlandirma>(); Time.captureFramerate = 25; Texture2D t = null;
                for (int i = 0; i < 250; i++) { var cam = Ekran(); cam.Render(); var eski = RenderTexture.active; RenderTexture.active = rt; t = t ? t : new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = eski; if (i % 2 == 0) File.WriteAllBytes(Path.Combine(d, $"{i / 2:000}.jpg"), t.EncodeToJPG(90)); yield return null; }
                Time.captureFramerate = 0; Object.Destroy(t); Kontrol($"giriş ekranı hareketli ({(mc ? mc.Sayi : 0)} parça)", mc && mc.Sayi > 10);
            }
            yield return Bas("Arka/Dugme_2"); yield return Bas("AyarlarPaneli/Pencere/KartlarDugmesi"); yield return Kartlar("menu"); yield return Bas("AyarlarPaneli/Pencere/KartlarDugmesi"); yield return Bekle(() => Bul<ProfilePanel>() && !Bul<ProfilePanel>().Moving, "kart sayfası"); var pp = Bul<ProfilePanel>();
            foreach (var c in GameManager.Instance.Config.characters.Where(x => x.cardStage))
            {
                string d = Path.Combine(Cikti, "kart-kareler", c.id); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); Ekran(); yield return null; Time.captureFramerate = 25; yield return Bas(pp.CardButton(c), c.id + " kartı"); var st = pp.Stage; Texture2D t = null;
                for (int i = 0; i < 375; i++) { var cam = Ekran(); st.Camera.Render(); cam.Render(); var eski = RenderTexture.active; RenderTexture.active = rt; t = t ? t : new Texture2D(1280, 820, TextureFormat.RGB24, false); t.ReadPixels(new Rect(320, 130, 1280, 820), 0, 0); RenderTexture.active = eski; File.WriteAllBytes(Path.Combine(d, $"{i:000}.jpg"), t.EncodeToJPG(93)); yield return null; }
                Time.captureFramerate = 0; Object.Destroy(t); Kontrol($"{c.id}: hareketli kart çalışıyor ({st.ParticleCount} parçacık, {(st.Blinks ? st.BlinkCount + " göz kırpma" : "göz kırpmasız")})", st.Running && st.ParticleCount > 5 && st.ParticleCount < 90 && (!st.Blinks || st.BlinkCount >= 2));
                yield return Bas("KartPaneli/AcikKart/Kart/Kapat"); Kontrol($"{c.id}: kapanırken animasyon duruyor", !st || !st.Running); yield return Bekle(() => !pp.Moving, "kartın kapanması", 4); yield return null; Kontrol($"{c.id}: kapanınca sahnesi siliniyor", !pp.Stage && Object.FindObjectsByType<CharacterCardStage>(FindObjectsSortMode.None).Length == 0);
            }
        }
        static IEnumerator YalnizEv() { yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; yield return Bas("Arka/Dugme_1"); yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node, "devam et"); yield return EvSenaryosu(); }
        static void Bagla()
        {
            SaveManager.FolderOverride = Path.Combine(Cikti, "test-kayit"); bas = EditorApplication.timeSinceStartup; EditorApplication.update += Adim;
            Application.logMessageReceived += (m, s, t) => { if (!(s ?? "").Contains("UnityEditor.Search") && (t == LogType.Error || t == LogType.Exception || t == LogType.Assert || (t == LogType.Warning && m.Contains("[NoraVN]")))) konsol.Add(m); };
        }
        static void Adim()
        {
            if (EditorApplication.timeSinceStartup - bas > 1500) { Kontrol("süre sınırı (1500 sn)", false); Son(); return; }
            if (!EditorApplication.isPlaying) return; if (EditorApplication.isPaused) EditorApplication.isPaused = false; Tara(); MuzikIzle();
            if (is_.Count == 0) is_.Push(SessionState.GetBool(Anahtar + ".Kopru", false) ? YalnizKopru() : SessionState.GetBool(Anahtar + ".Kart", false) ? YalnizKart() : SessionState.GetBool(Anahtar + ".Yangin", false) ? YalnizYangin() : SessionState.GetBool(Anahtar + ".Ev", false) ? YalnizEv() : SessionState.GetBool(Anahtar + ".Mektup", false) ? YalnizMektup() : SessionState.GetBool(Anahtar + ".Mezar", false) ? YalnizMezar() : Senaryo()); if (EditorApplication.timeSinceStartup < bekle) return;
            try
            {
                var e = is_.Peek(); if (!e.MoveNext()) { is_.Pop(); if (is_.Count == 0) Son(); return; }
                if (e.Current is IEnumerator alt) is_.Push(alt); else if (e.Current is float sn) bekle = EditorApplication.timeSinceStartup + sn;
            }
            catch (Exception x) { Kontrol("test durdu: " + x, false); Son(); }
        }
        static void Son()
        {
            EditorApplication.update -= Adim; SessionState.SetBool(Anahtar, false); SessionState.SetBool(Anahtar + ".Kopru", false); SessionState.SetBool(Anahtar + ".Kart", false); SessionState.SetBool(Anahtar + ".Yangin", false); SessionState.SetBool(Anahtar + ".Ev", false); SessionState.SetBool(Anahtar + ".Mektup", false); SessionState.SetBool(Anahtar + ".Mezar", false); EditorUtility.audioMasterMute = false; DilSonucu(); Kontrol($"Console'da hata yok ({konsol.Count})", konsol.Count == 0); foreach (var k in konsol) rapor.AppendLine("   konsol: " + k);
            rapor.AppendLine($"SONUÇ: {gecen} geçti, {hata} kaldı"); File.WriteAllText(Path.Combine(Cikti, "test_raporu.txt"), rapor.ToString()); Debug.Log("[NoraVN.Test]\n" + rapor); EditorApplication.Exit(hata == 0 ? 0 : 2);
        }
        /// <summary>3B evin testi (NoraVNKopru/Editor bağlar).</summary>
        public static Func<IEnumerator> EvSenaryosu, MezarSenaryosu;
        public static void Kontrol(string ad, bool ok) { rapor.AppendLine((ok ? "GEÇTİ  " : "KALDI  ") + ad); if (ok) gecen++; else hata++; }
        static T Bul<T>() where T : Object => Object.FindFirstObjectByType<T>();
        static GameObject Ad(string yol) { foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var t = c.transform.Find(yol); if (t) return t.gameObject; } return null; }

        /// <summary>Tuvalleri 1920x1080'lik bir dokuya çizdirir (toplu modda ekran yoktur).</summary>
        static Camera Ekran()
        {
            if (!rt) rt = new RenderTexture(1920, 1080, 24); var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c => c.isActiveAndEnabled && !c.GetComponentInParent<CharacterCardStage>()); if (!cam) return null; cam.targetTexture = rt;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 1; } return cam;
        }
        static IEnumerator Foto(string ad)
        {
            Ekran(); yield return null; yield return null; var cam = Ekran(); Canvas.ForceUpdateCanvases(); cam.Render(); var eski = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); RenderTexture.active = eski;
            File.WriteAllBytes(Path.Combine(Cikti, ad + ".png"), t.EncodeToPNG()); Object.Destroy(t);
        }
        static IEnumerator Bas(Component hedef, string ad)
        {
            Ekran(); yield return null; yield return null; var cam = Ekran(); var r = (RectTransform)hedef.transform; var c = new Vector3[4]; r.GetWorldCorners(c); var p = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) / 2) };
            var l = new List<RaycastResult>(); EventSystem.current.RaycastAll(p, l); var ust = l.Count > 0 ? l[0].gameObject : null; var alan = ust ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(ust) : null;
            if (alan != hedef.gameObject) { Kontrol($"{ad} tıklanabiliyor (üstteki: {(ust ? ust.name : "hiçbir şey")})", false); yield break; }
            ExecuteEvents.Execute(alan, p, ExecuteEvents.pointerClickHandler); yield return null;
        }
        static IEnumerator Bas(string yol) { var g = Ad(yol); if (!g || !g.activeInHierarchy) { Kontrol("düğme bulunamadı: " + yol, false); yield break; } yield return Bas(g.transform, yol); }
        static IEnumerator Bekle(Func<bool> kosul, string ad, double sn = 20) { double s = EditorApplication.timeSinceStartup + sn; while (!kosul()) { if (EditorApplication.timeSinceStartup > s) { Kontrol("beklendi: " + ad, false); yield break; } yield return null; } }

        /// <summary>Verilen düğüme kadar diyalogları gerçek tıklamayla geçer.</summary>
        static IEnumerator SatirGec() { yield return Bekle(() => !Ad("Karartma").GetComponent<CanvasGroup>().blocksRaycasts, "ekran karartmasının açılması", 5); var d = Bul<DialogueManager>(); var a = Bul<ClickArea>(); var s = Bul<StoryManager>(); var n = s.Node; int l = s.Line; if (d.IsTyping) yield return Bas(a, "diyalog alanı"); if (s.Node == n && s.Line == l && d.IsOpen) yield return Bas(a, "diyalog alanı"); }

        /// <summary>Düğümün bütün satırlarını geçer; düğüm, mini oyun ya da seçenek gelince durur.</summary>
        static IEnumerator DugumGec(string id)
        {
            var st = Bul<StoryManager>(); var mo = Bul<MinigameManager>(); var ch = Bul<ChoiceManager>(); double s = EditorApplication.timeSinceStartup + 60;
            while (st.Node.id.StartsWith(id) && !mo.Active && !ch.IsOpen && !Bul<CutscenePlayer>().IsPlaying && EditorApplication.timeSinceStartup < s) { if (Bul<DialogueManager>().IsOpen) yield return SatirGec(); yield return null; }
        }
        /// <summary>Bütün metinler kutuya sığıyor mu: diyalog kutusu ve nesne paneli aynı yazı ayarlarıyla ölçülür.</summary>
        static void Tasma(StoryChapter b)
        {
            var d = Bul<DialogueManager>(); var govde = Ad("HikayeKatmani/DiyalogKutusu/Metin").GetComponent<TMP_Text>(); var kutu = (RectTransform)govde.transform.parent; float yuk = kutu.rect.height - 68; var tasan = new List<string>();
            foreach (var n in b.nodes) { for (int i = 0; i < n.lines.Count; i++) { var l = n.lines[i]; float sol = l.speaker && l.speaker.Portrait(l.expression) ? 270 : 90; float h = govde.GetPreferredValues(Dil.T(l.text), kutu.rect.width - sol - 100, 0).y; if (h > yuk) tasan.Add($"{n.id} satır {i + 1} ({h:F0}/{yuk:F0})"); } }
            var m = Bul<StoryManager>() ? Object.FindFirstObjectByType<InspectView>(FindObjectsInactive.Include).transform.Find("NesneMetni/Metin").GetComponent<TMP_Text>() : null;
            foreach (var n in b.nodes) foreach (var s in n.inspectSpots) { float h = m.GetPreferredValues(Dil.T(s.text), 1320, 0).y; if (h > 152) tasan.Add($"{n.id} nesne {s.name} ({h:F0}/152)"); if (s.area.xMin < 0 || s.area.yMin < 0 || s.area.xMax > 1920 || s.area.yMax > 1080) tasan.Add($"{n.id} nesne {s.name}: görselin dışında"); }
            Kontrol($"bütün metinler kutulara sığıyor ({tasan.Count} taşma)", tasan.Count == 0); foreach (var t in tasan) rapor.AppendLine("   " + t);
            Kontrol("oyunda yer tutucu metin kalmadı", !b.nodes.Any(n => n.lines.Any(l => l.text.Contains("[Yer tutucu]")) || n.choices.Any(c => c.text.Contains("[Yer tutucu]")) || n.choicePrompt.Contains("[Yer tutucu]")));
        }
        /// <summary>Fanuslarda büyüteç: nesneye gerçek tıklama, metin, yaklaştıkça yükselen ses.</summary>
        static IEnumerator Fanuslar()
        {
            yield return Bas("HikayeKatmani/Buyutec"); yield return .4f; var v = Bul<InspectView>(); var n = Bul<StoryManager>().Node; Kontrol($"fanuslarda incelenecek nesneler işaretli ({v.MarkerCount})", v.MarkerCount == n.inspectSpots.Count(x => !x.hidden) && v.MarkerCount >= 5); yield return Foto("inceleme_fanus_1");
            var isaretler = GameObject.Find("ArkaPlan/Simdiki").transform; foreach (var s in n.inspectSpots.Where(x => x.sound && !x.hidden))
            {
                v.PointerOverride = new Vector2(s.area.center.x, s.area.center.y); yield return 1.2f; float yakin = v.VolumeOf(s.name); v.PointerOverride = new Vector2(s.area.center.x < 960 ? 1900 : 20, 20); yield return 1.2f; float uzak = v.VolumeOf(s.name); Kontrol($"{s.name}: yakında ses {yakin:F2}, uzakta {uzak:F2}", yakin > .2f && uzak < .02f);
                if (s.once) { yield return s.sound.length; v.PointerOverride = s.area.center; yield return .8f; Kontrol($"{s.name}: sesi yalnızca bir kez duyuluyor", !v.IsPlaying(s.name)); v.PointerOverride = new Vector2(20, 20); yield return .8f; }
            }
            var hedef = n.inspectSpots.First(x => x.name == "Mektup fanusu"); var cam = Ekran(); var p = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(cam, isaretler.Find("Isaret_Mektup fanusu").position) }; p.pressPosition = p.position; var l = new List<RaycastResult>(); EventSystem.current.RaycastAll(p, l);
            ExecuteEvents.ExecuteHierarchy(l[0].gameObject, p, ExecuteEvents.pointerClickHandler); yield return .2f; Kontrol("kötü anılar az: kavga bir, cam iki kez; hepsi kısa", n.inspectSpots.Count(x => x.once) == 3 && n.lines.Count(x => x.sound && x.sound.name == "Ani_Cam") == 1 && n.lines.All(x => !x.sound || x.sound.length < 4.6f) && n.lines.Any(x => x.sound && x.sound.name == "Ani_Bebek")); Kontrol("tıklanan fanusun metni açılıyor", v.Selected == hedef); yield return Foto("inceleme_fanus_2"); yield return Bas("Inceleme/GeriDon"); yield return null; Kontrol("büyüteçten çıkınca işaretler siliniyor", isaretler.childCount == 0); yield return .3f;
        }

        static IEnumerator Senaryo()
        {
            Directory.CreateDirectory(Cikti); var sorun = VNDenetim.Hatalar(); Kontrol($"hikâye verisi denetimi ({sorun.Count} sorun)", sorun.Count == 0); foreach (var s in sorun) rapor.AppendLine("   " + s);
            // --- ana menü
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); SesDinle(); yield return .5f; Kontrol("kayıt yokken Devam Et kapalı", !Bul<MainMenu>().CanResume); yield return Foto("01_ana_menu");
            yield return Bas("Arka/Dugme_2"); Kontrol("ayarlar ana menüden açılıyor", Ad("AyarlarPaneli").activeSelf); yield return Foto("02_ayarlar"); Bul<SettingsPanel>().MusicSlider.value = .35f;
            { string ilk = Dil.Kod, oteki = ilk == "tr" ? "en" : "tr"; var baslik = Ad("AyarlarPaneli/Pencere/Baslik").GetComponent<TMP_Text>(); var basla = Ad("Arka/Dugme_0/Yazi").GetComponent<TMP_Text>(); string b0 = basla.text, a0 = baslik.text; yield return DilDegistir(oteki); Kontrol($"dil değişince yazılar hemen değişiyor ({a0} > {baslik.text}, {b0} > {basla.text})", baslik.text != a0 && basla.text != b0); Kontrol("dil seçimi dosyaya kaydediliyor", KayitliDil() == oteki); yield return Foto("02b_ayarlar_oteki_dil"); yield return DilDegistir(ilk); Kontrol("ilk dile geri dönülüyor", baslik.text == a0 && KayitliDil() == ilk); }
            yield return Bas("AyarlarPaneli/Pencere/KartlarDugmesi"); yield return Kartlar("menu"); Kontrol("kartlar kapanınca ayarlar yerinde", Ad("AyarlarPaneli").activeSelf); yield return Bas("AyarlarPaneli/Pencere/Kapat");
            yield return Bas("Arka/Dugme_3"); Kontrol("çıkışta onay soruluyor", Ad("OnayPenceresi").activeSelf); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("Arka/Dugme_0");
            // --- yükleme
            yield return Bekle(() => Bul<LoadingScreen>(), "yükleme ekranı"); float once = -1; bool artan = true, gercek = true, foto = false; int ornek = 0; LoadingScreen y;
            var kosu = new HashSet<int>(); while ((y = Bul<LoadingScreen>()) && SceneManager.GetActiveScene().name == "VN_Yukleme") { if (y.Shown < once) artan = false; if (y.Shown > y.Real + .0001f) gercek = false; once = y.Shown; ornek++; if (!foto && y.Shown > .4f) { foto = true; yield return Foto("03_yukleme"); } kosu.Add(y.Frame); yield return null; } Kontrol($"yükleme ekranında çocuk koşuyor ({kosu.Count} kare)", kosu.Count >= 10);
            Kontrol($"yükleme yüzdesi geri gitmeden %100'e ulaştı ({ornek} örnek, son {once:P0})", artan && once >= .999f); Kontrol("yüzde gerçek yükleme ilerlemesini aşmadı", gercek);
            // --- ilk düğüm, yazı efekti
            yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<DialogueManager>().IsOpen, "ilk düğüm"); var st = Bul<StoryManager>(); var dl = Bul<DialogueManager>(); var ui = Bul<UIManager>(); var gm = GameManager.Instance;
            Kontrol("hikâye nar ağaçlı köyde başlıyor", st.Node.id == "0a_Koy" && Bul<BackgroundManager>().Current.id == "Koy"); yield return .7f; Kontrol($"yazı harf harf geliyor ({dl.VisibleCharacters}/{dl.FullText.Length})", dl.IsTyping && dl.VisibleCharacters > 0 && dl.VisibleCharacters < dl.FullText.Length);
            yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("ilk tık yazıyı tamamlıyor", !dl.IsTyping && st.Line == 0); yield return Foto("04_koy"); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("ikinci tık sonraki satıra geçiyor", st.Line == 1);
            yield return SatirGec();
            // --- nar ağacı ve anı
            var cp = Bul<CutscenePlayer>(); double n0 = EditorApplication.timeSinceStartup; yield return Bekle(() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(m => m.GetType().Name == "PomegranateDrop" && (m.GetType().GetProperty("CurrentState").GetValue(m).ToString() is "Falling" or "Rolling")), "narın kopması", 20); double n1 = EditorApplication.timeSinceStartup - n0; Kontrol($"nar erken kopuyor ({n1:F1} sn)", n1 < 5.5); yield return Bekle(() => cp.CanContinue, "nar ağacı sahnesi", 40); Kontrol("nar ağacı sahnesi oynuyor", SceneManager.GetSceneByName("NarAgaci").isLoaded); var nar = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "PomegranateDrop"); string ndr = nar.GetType().GetProperty("CurrentState").GetValue(nar).ToString(); Kontrol($"Devam görünmeden önce nar düştü ({ndr})", ndr == "Rolling" || ndr == "Resting"); yield return Foto("hazir_sahne_nar"); yield return Bas("Devam"); yield return Bekle(() => !cp.IsPlaying, "nar sahnesinden dönüş"); Kontrol("nar sahnesi kapandı", SceneManager.sceneCount == 1);
            yield return Bekle(() => dl.IsOpen, "nar ağacı metni"); yield return SatirGec(); yield return Bekle(() => st.Node.id == "0c_NarAnisi" && cp.IsVideoPlaying, "nar anısı videosu", 20); Kontrol("nar anısı videosu nar ağacından hemen sonra başlıyor", cp.IsVideoPlaying && !dl.IsOpen);
            double nv = 0; int nk = 0; double ns = EditorApplication.timeSinceStartup + 30; while (cp.IsVideoPlaying && EditorApplication.timeSinceStartup < ns) { nv = System.Math.Max(nv, cp.VideoTime); if (nk < 2 && cp.VideoTime > 2 + nk * 4) yield return Foto("nar_videosu_" + ++nk); yield return null; }
            Kontrol($"nar anısı videosu sonuna kadar oynadı ({nv:F1} sn)", nv > 9 && !cp.VideoFailed); yield return Bekle(() => dl.IsOpen, "nar anısı metni"); Kontrol("videodan sonra anlatım gerçek görselle geliyor", !Bul<BackgroundManager>().Current.placeholder); yield return 1.3f; yield return Foto("nar_anisi"); yield return DugumGec("0c");
            Tasma(gm.Config.chapters[0]); yield return Bekle(() => st.Node.id == "00a0_NoraEvi3B", "3B ev"); Kontrol("nar anısından sonra 3B ev geliyor", st.Node.cutsceneScene == "NoraEvi"); yield return EvSenaryosu();
            // --- konuşma sesi: menüde durur, satır geçilince kesilir
            yield return Bekle(() => dl.IsOpen && st.Node.id.StartsWith("01"), "köprü metni"); yield return .6f; Kontrol("satırın sesi çalıyor", gm.Audio.VoicePlaying); yield return Bas("UstMenu/MenuDugmesi"); yield return .3f; Kontrol("menü açılınca ses duruyor", !gm.Audio.VoicePlaying); yield return Bas("UstMenu/MenuDugmesi"); yield return .2f; Kontrol("menü kapanınca ses sürüyor", gm.Audio.VoicePlaying); var onceki = gm.Audio.Voice; yield return SatirGec(); yield return null; Kontrol("satır geçilince önceki ses kesiliyor", onceki && gm.Audio.Voice != onceki);
            yield return Bekle(() => st.Node.id.StartsWith("01"), "1. düğüm"); Kontrol("çatı katından sonra ikinci evren köprüde başlıyor", Bul<BackgroundManager>().Current.id == "Kopru"); yield return DugumGec("01"); yield return Bekle(() => st.Node.id.StartsWith("02") && dl.IsOpen, "2. düğüm"); yield return SatirGec(); yield return 1.2f; Kontrol("köprüde Nova ve ikinci Nora yok", Bul<CharacterManager>().VisibleCount == 0 && !Bul<CharacterManager>().IsVisible(gm.Config.characters[0])); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); yield return Foto("05_nora_konusuyor");
            // --- büyüteç
            yield return Bas("HikayeKatmani/Buyutec"); yield return .4f; var hg = Ad("HikayeKatmani").GetComponent<CanvasGroup>(); Kontrol("büyüteç diyaloğu ve karakterleri gizliyor", ui.Inspecting && hg.alpha == 0); int satir = st.Line; dl.Advance(); Kontrol("büyüteçte hikâye ilerlemiyor", st.Line == satir);
            Bul<BackgroundManager>().ZoomBy(.6f); yield return .6f; yield return Foto("06_buyutec"); yield return Bas("Inceleme/GeriDon"); Kontrol("geri dönünce diyalog geliyor", !ui.Inspecting && hg.alpha == 1); yield return .5f;
            // --- üst menü
            yield return Bas("UstMenu/MenuDugmesi"); yield return Foto("07_ust_menu"); dl.Advance(); Kontrol("menü açıkken hikâye duruyor", st.Line == satir && ui.Blocked);
            yield return Bas("UstMenu/MenuListesi/Secenek_0"); yield return Kartlar("oyun"); Kontrol("kartlara bakmak hikâyeyi ilerletmiyor", st.Line == satir);
            yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_4"); Kontrol("oyundan çıkışta onay soruluyor", Ad("OnayPenceresi").activeSelf); yield return Foto("09_cikis_onayi"); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_2"); Kontrol("ayarlar oyunda açılıyor", Ad("AyarlarPaneli").activeSelf);
            { string ilk = Dil.Kod, oteki = ilk == "tr" ? "en" : "tr", kayit = File.ReadAllText(Path.Combine(SaveManager.Folder, "kayit.json")); var govde = Ad("HikayeKatmani/DiyalogKutusu/Metin").GetComponent<TMP_Text>(); string m0 = govde.text; yield return DilDegistir(oteki); Kontrol($"ekrandaki diyalog yarıda dil değiştiriyor ({m0} > {govde.text})", govde.text != m0 && govde.text.Length > 0); Kontrol("dil değişimi hikâye kaydına ve yerine dokunmuyor", File.ReadAllText(Path.Combine(SaveManager.Folder, "kayit.json")) == kayit && st.Line == satir); yield return Foto("09b_oteki_dil"); yield return DilDegistir(ilk); Kontrol("diyalog ilk diline dönüyor", govde.text == m0); }
            yield return Bas("AyarlarPaneli/Pencere/Kapat");
            // --- seçim ve puan
            yield return DugumGec("02"); var ch = Bul<ChoiceManager>(); yield return Bekle(() => ch.IsOpen, "seçenekler"); Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0].onClick.Invoke(); Kontrol("seçenek açılır açılmaz gelen tık seçim yapmıyor", ch.IsOpen); Kontrol("köprüde iki seçenek var", ch.Count == 2); yield return .4f; yield return Foto("10_secenek"); int onceP = gm.Stats.Total(gm.Config);
            yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0], "1. seçenek"); Kontrol("seçim puan kazandırıyor", gm.Stats.Total(gm.Config) == onceP + 1); Kontrol("önemli karar kayda geçiyor", gm.Save.Current.decisions.Exists(d => d.key == "kopru_karari"));
            yield return Bekle(() => st.Node.id == "02a_KenaraYaklas" && dl.IsOpen, "köprü seçiminin sonucu"); yield return Foto("kopru_sonuc"); yield return SatirGec(); yield return Bekle(() => st.Node.id.StartsWith("03"), "3. düğüm"); yield return .4f; yield return SatirGec(); yield return 1f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("köprü cini kendi görseli ve portresiyle sahnede", st.Node.lines[st.Line].speaker.id == "KopruBekcisi" && !st.Node.lines[st.Line].speaker.placeholder && st.Node.lines[st.Line].speaker.expressions.Count == 4); Kontrol("bekçi sahneye tek başına giriyor, ikinci Nora yok", Bul<CharacterManager>().VisibleCount == 1 && !Bul<CharacterManager>().IsVisible(gm.Config.characters[0])); Kontrol("özellik adları Cesaret, Şefkat, Hafıza", string.Join(",", gm.Config.stats.Select(s => s.displayName)) == "Cesaret,Şefkat,Hafıza"); yield return Foto("11_bekci");
            yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_1"); yield return .2f; yield return Foto("12_puanlar"); yield return Bas("PuanPaneli/Pencere/Kapat");
            // --- ana menüye dön, devam et
            int l0 = st.Line, p0 = gm.Stats.Total(gm.Config); yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_3"); yield return Bas("OnayPenceresi/Pencere/Evet"); yield return Bekle(() => Bul<MainMenu>(), "ana menüye dönüş"); yield return .4f;
            Kontrol("kayıt varken Devam Et açık", Bul<MainMenu>().CanResume); gm.Stats.ResetAll(gm.Config); yield return Bas("Arka/Dugme_0"); Kontrol("kayıt varken yeni oyun uyarı veriyor", Ad("OnayPenceresi").activeSelf); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("Arka/Dugme_1"); yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<DialogueManager>().IsOpen, "devam et");
            st = Bul<StoryManager>(); dl = Bul<DialogueManager>(); Kontrol($"Devam Et aynı düğüm ve satırdan açılıyor ({st.Node.id}, satır {st.Line + 1})", st.Node.id.StartsWith("03") && st.Line == l0); Kontrol("puanlar kayıttan geliyor", gm.Stats.Total(gm.Config) == p0); Kontrol("sahnedeki karakterler geri geliyor", Bul<CharacterManager>().VisibleCount == 1); Kontrol("tek sistem nesnesi var", Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length == 1);
            // --- bölümün kalanı
            var gorulen = new HashSet<string> { "0a", "0b", "0c", "00a0", "01", "02", "03" }; var noraK = gm.Config.characters[0]; bool anneGeldi = false, novaErken = false, suBakildi = false; var novaK = gm.Config.characters[1]; var cekilen = new HashSet<string>(); double sinir = EditorApplication.timeSinceStartup + 900; var cu = Bul<CutscenePlayer>(); var mg = Bul<MinigameManager>(); ch = Bul<ChoiceManager>(); var son = Ad("BolumSonu");
            while (!son.activeSelf && EditorApplication.timeSinceStartup < sinir)
            {
                string no = st.Node.id.Split('_')[0]; if (gorulen.Add(no)) { if (no == "09") Kontrol("Fanusların ülkesine varmadan 08:59 oynandı", gm.Save.Current.completedMinigames.Contains("YolAyrimi0859")); if (st.Node.background.id == "Kopru") Kontrol("köprüde ikinci Nora yok: olay " + no, !Bul<CharacterManager>().IsVisible(noraK)); }
                if (st.Node.cutsceneScene is "VN_KusMektup" or "LetterIntroduction" or "IkinciEvrenTanitim" or "PocketWatchPrototype" or "LumiLabirent" or "HouseFire" or "YananEv_BirinciKat" or "Mezarlik" or "LetheGolu") { if (cu.IsPlaying) { if (st.Node.cutsceneScene == "LetheGolu") yield return Lethe(); if (st.Node.cutsceneScene == "Mezarlik") { yield return MezarSenaryosu(); yield return Bekle(() => !cu.IsPlaying, "mezarlık dönüşü"); Kontrol("Mezarlik kapandı", !SceneManager.GetSceneByName("Mezarlik").isLoaded); continue; } yield return Sahne(cu, st.Node, no); } else if (mg.Active is ClockCodeGame sa) yield return Saat(sa); else if (ch.IsOpen) { Kontrol("yangında üç seçenek var", ch.Count == 3); yield return .5f; yield return Foto("yangin_secenek"); yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[2], "inkâr et"); } else if (dl.IsOpen) yield return SatirGec(); yield return null; continue; }
                if (cu.IsPlaying && st.Node.cutsceneScene == "DilekAgaci" && cekilen.Add("dilek")) yield return Dilek();
                if (cu.IsPlaying && no == "09d" && cekilen.Add("satis")) { yield return Bekle(() => cu.IsVideoPlaying, "satılan anı videosu", 20); Kontrol("anı satışında seçenek çıkmıyor", !ch.IsOpen); double gv = 0; bool f1 = false; while (cu.IsVideoPlaying) { gv = System.Math.Max(gv, cu.VideoTime); if (!f1 && cu.VideoTime > 4) { f1 = true; yield return Foto("satis_videosu"); } yield return null; } Kontrol($"satılan anı sonuna kadar oynadı ({gv:F1} sn)", gv > 9 && !cu.VideoFailed); yield return Bekle(() => dl.IsOpen, "Nora'nın mızmızlanması", 10); yield return .8f; Kontrol("satıştan sonra Nora ile Tempus sahnede", Bul<CharacterManager>().VisibleCount == 2 && st.Node.lines[st.Line].speaker.id == "Nora"); yield return Foto("satis_sonrasi"); }
                if (cu.IsPlaying && no == "13b" && cekilen.Add("gemi")) { yield return Bekle(() => cu.IsVideoPlaying, "kâğıt gemi videosu", 20); double gv = 0; int gk = 0; while (cu.IsVideoPlaying) { gv = System.Math.Max(gv, cu.VideoTime); if (gk < 2 && cu.VideoTime > 2 + gk * 4) yield return Foto("gemi_videosu_" + ++gk); yield return null; } Kontrol($"seçilen anının videosu sonuna kadar oynadı ({gv:F1} sn)", gv > 9 && !cu.VideoFailed); }
                if (cu.IsPlaying) { yield return Bekle(() => cu.CanContinue || !cu.IsPlaying, "hazır sahne", 50); if (cu.CanContinue) { Kontrol($"hazır sahne oynadı: {st.Node.cutsceneScene}", SceneManager.GetSceneByName(st.Node.cutsceneScene).isLoaded); yield return Foto("hazir_sahne_" + no); yield return Bas("Devam");
                    if (st.Node.memoryVideo) { yield return Bekle(() => cu.IsVideoPlaying, "anı videosu", 20); Kontrol("kurdeleden sonra anı videosu başlıyor", cu.IsVideoPlaying && !cu.CanContinue); double son0 = 0; int vk = 0; double vs = EditorApplication.timeSinceStartup + 30; while (cu.IsVideoPlaying && EditorApplication.timeSinceStartup < vs) { son0 = System.Math.Max(son0, cu.VideoTime); if (vk < 3 && cu.VideoTime > 1.5 + vk * 3.5) yield return Foto("ani_dilek_" + ++vk); yield return null; } Kontrol($"anı videosu sonuna kadar oynadı ({son0:F1} sn)", son0 > st.Node.memoryVideo.length - .6 && !cu.VideoFailed); }
                     yield return Bekle(() => !cu.IsPlaying, "hazır sahneden dönüş", 25); Kontrol("hazır sahne kapandı", SceneManager.sceneCount == 1); } continue; }
                if (mg.Active is RouteMapGame yol) { yield return Yol(yol); continue; } if (mg.Active is DirectionGame yn) { yield return Yon(yn); continue; } if (mg.Active is ClockCodeGame saat) { yield return Saat(saat); continue; } if (mg.Active is MemoryPuzzleGame pz) { yield return Puzzle(pz); continue; }
                if (ch.IsOpen) { yield return .3f; yield return Foto("son_secim"); yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0], "anıyı gör"); yield return null; continue; }
                if (no == "08" && dl.IsOpen && !suBakildi) { suBakildi = true; var su = gm.Audio.GetComponents<AudioSource>().First(a => a.clip && a.clip == gm.Audio.Ambience); yield return 1.8f; Kontrol($"çeşmede konuşurken su sesi kısık ({su.volume:F2})", su.volume > .1f && su.volume < .22f); }
                if (no == "14" && dl.IsOpen && cekilen.Add("cin" + st.Line)) { yield return 1.1f; var cinK = gm.Config.characters.First(c => c.id == "KopruBekcisi"); bool gor = Bul<CharacterManager>().IsVisible(cinK); if (st.Line < 2) yield return Foto("kopru_cin_" + (st.Line + 1)); if (st.Line == 1) Kontrol("taşlar yerinde durunca Köprü Cini gülümsüyor", gor && Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Any(i => i.sprite && i.sprite.name == "CH_KopruBekcisi_Gulumser")); if (st.Line == 2) Kontrol("Nora karşıya geçerken cin kayboluyor", !gor); }
                if (no == "15" && Bul<CharacterManager>().IsVisible(gm.Config.characters[2])) anneGeldi = true;
                if (no == "04" && dl.IsOpen && st.Line == 1 && cekilen.Add("pelerin")) { for (int i = 1; i <= 4; i++) { yield return Foto("pelerin_" + i); yield return .35f; } Kontrol("pelerin pırıltıyla giyiliyor, sesi var", st.Node.lines[1].cardFrom && st.Node.lines[1].sound && st.Node.lines[1].card.name.Contains("Pelerin")); }
                if (no == "08" && Bul<CharacterManager>().IsVisible(novaK)) { if (cekilen.Add("nova")) { yield return 1.2f; Kontrol("Nova çeşmede ilk kez görünüyor", !novaErken); yield return Foto("cesme_nova"); } } else if (no != "08") novaErken |= Bul<CharacterManager>().IsVisible(novaK);
                if (dl.IsOpen) { string anah = no + "_" + st.Line; if (no == "09" && st.Node.lines[st.Line].speaker && st.Node.lines[st.Line].speaker.id == "Isimsiz" && cekilen.Add("tempus")) { yield return 1.3f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("Nora ile Tempus karşı karşıya, adı Tempus görünüyor", Bul<CharacterManager>().VisibleCount == 2 && st.Node.lines[st.Line].speaker.displayName == "Tempus"); yield return Foto("dugum_09_isimsiz"); yield return Fanuslar(); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); } else if (string.CompareOrdinal(no, "04") >= 0 && (st.Line == 1 || st.Node.lines.Count - 1 == st.Line) && cekilen.Add(anah)) { yield return 1.3f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); yield return Foto("dugum_" + no + (st.Line == 1 ? "" : "_son")); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); } else if (Ad("GecisCanvas") == null && !cu.IsPlaying) yield return SatirGec(); }
                yield return null;
            }
            Kontrol("yol ayrımı arka planı gerçek görsel", !AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(VNYol.Veri + "/ArkaPlanlar/YolAyrimi.asset").placeholder);
            Kontrol("Lethe Gölü arka planı gerçek görsel", !AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(VNYol.Veri + "/ArkaPlanlar/LetheNehri.asset").placeholder);
            Kontrol($"bütün düğümler oynandı ({gorulen.Count}/34; seçilmeyen iki yangın yolu dışında)", gorulen.Count == 34); Kontrol("sıra doğru: cin, tanıtım, Dilek Ağacı, tavşan, çeşme, kuş, yol ayrımı, cep saati, Lethe, Fanuslar, yangın, kabul, anı, mektup, köprü, hastane, mezarlık", string.Join(" ", gorulen).Contains("04 04b 05a 05 06 06a 08 07a 07 09a 09b 09c 10 10b 09 09d 11a 11 11d 11e 13 13b 12 12b 14 15 16")); Kontrol("bölüm sonu ekranı açıldı", son.activeSelf); FinalYazisi(); Kontrol("anne hastanede konuştu, son sahne mezarlık", Bul<BackgroundManager>().Current.id == "Mezarlik" && anneGeldi); Kontrol("Nova çeşmeden başka yerde görünmedi", !novaErken); Kontrol("çizim ayarı 2B hâline döndü", QualitySettings.renderPipeline && QualitySettings.renderPipeline.name == "UniversalRP"); Kontrol("imleç serbest", Cursor.lockState == CursorLockMode.None && Cursor.visible); yield return .3f; yield return Foto("bolum_sonu");
            SesKontrol(gm.Config.chapters[0]); Kontrol("iki müzik de duyuldu", muzikDuyulan.Count == 2);
            var sv = gm.Save.Current; Kontrol($"dört mini oyun tamamlandı olarak kayıtlı ({string.Join(", ", sv.completedMinigames)})", sv.completedMinigames.Count == 4); Kontrol("toplam puan doğru: 2 seçim + yangın seçimi 2 + 2 mini oyun + labirent = 10", gm.Stats.Total(gm.Config) == 10); Kontrol("kayıt dosyası diskte ve bölüm bitti işaretli", File.ReadAllText(Path.Combine(SaveManager.Folder, "kayit.json")).Contains("\"chapterFinished\": true")); Kontrol("ayar değişikliği dosyada", JsonUtility.FromJson<SettingsData>(File.ReadAllText(Path.Combine(SaveManager.Folder, "ayarlar.json"))).music is > .34f and < .36f);
            yield return Bas("BolumSonu/Pencere/AnaMenu"); yield return Bekle(() => Bul<MainMenu>(), "bölüm sonundan ana menü"); Kontrol("bölüm sonundan ana menüye dönülüyor", Bul<MainMenu>());
        }
        // ---- müzik: her karede bakılır; yanlış müzik, konuşma üstünde yüksek müzik ya da hazır sahnede susmayan müzik yazılır
        static readonly HashSet<string> muzikHata = new HashSet<string>(), muzikDuyulan = new HashSet<string>(); static float mzSahne, mzKonus, mzSon; static double mzAn;
        static void MuzikIzle()
        {
            if (!Application.isPlaying || !GameManager.Instance || !GameManager.Instance.Audio) return; double an = EditorApplication.timeSinceStartup; float dt = Mathf.Min(.1f, (float)(an - mzAn)); mzAn = an; var st = Bul<StoryManager>(); if (!st || !st.Node) return;
            var a = GameManager.Instance.Audio; var cu = Bul<CutscenePlayer>(); var d = Bul<DialogueManager>(); float ses = a.MusicVolume; bool sahne = cu && cu.IsPlaying;
            mzSahne = sahne ? mzSahne + dt : 0; mzKonus = a.VoicePlaying && !sahne ? mzKonus + dt : 0; string id = st.Node.id;
            if (!sahne && d && d.IsOpen) { string b = VNMuzik.Beklenen(id), c = a.Music ? a.Music.name : null; if (b != c) muzikHata.Add($"{id}: müzik {c ?? "yok"}, beklenen {b ?? "yok"}"); if (c != null && ses > .02f) muzikDuyulan.Add(c); }
            float taban = GameManager.Instance.Save.Settings.music * .32f; if (mzKonus > 1.5f && ses > taban * .4f + .001f) muzikHata.Add($"{id}: konuşurken müzik kısılmadı ({ses:F3})"); if (mzSahne > 4 && ses > .001f) muzikHata.Add($"{id}: hazır sahnede müzik susmadı ({ses:F3})"); mzSon = ses;
        }
        static void MuzikSonucu() { Kontrol($"müzik doğru yerlerde çalıyor, konuşurken kısılıyor, hazır sahnelerde susuyor (duyulan: {string.Join(", ", muzikDuyulan)}; {muzikHata.Count} hata)", muzikHata.Count == 0); foreach (var x in muzikHata) rapor.AppendLine("   " + x); }
        static readonly HashSet<string> duyulan = new HashSet<string>();
        /// <summary>Hazır sahnenin kendi kaynağından çalan ses (dua).</summary>
        public static void Duyuldu(string ad) => duyulan.Add(ad);
        static void SesDinle() { duyulan.Clear(); GameManager.Instance.Audio.VoiceStarted += c => duyulan.Add(c.name); }
        /// <summary>Projedeki her seslendirme bağlı mı ve oynanan yolda gerçekten başladı mı.</summary>
        static void SesKontrol(StoryChapter b)
        {
            var hepsi = AssetDatabase.FindAssets("t:AudioClip", new[] { VNSeslendirme.Klasor }).Select(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g))).ToList(); var eksik = hepsi.Where(a => !duyulan.Contains(a) && !a.StartsWith("VO_11c_") && a != "VO_02_KirikKopru_N02_Anlatici" && !a.StartsWith("VO_11b_")).ToList();
            Kontrol($"seslendirmeler oyunda çaldı ({duyulan.Count}/{hepsi.Count}; seçilmeyen köprü ve yangın yolları dışında)", eksik.Count == 0); foreach (var a in eksik) rapor.AppendLine("   çalmadı: " + a);
        }
        // Koridor ve Tablo: evin 2B hâlinin testleri. 3B ev gelince akıştan çıktılar; 2B bölüme dönülürse Senaryo'dan çağrılır.
        static IEnumerator Koridor(SearchRoomGame g)
        {
            yield return null; Button N(string ad) => g.GetComponentsInChildren<Button>(true).First(b => b.name == "Nokta_" + ad); yield return Foto("ev_koridor"); yield return Bas(N("Soldaki kapı"), "soldaki kapı"); Kontrol("anahtarsız kapı açılmıyor", !g.Opened && g.Feedback.Contains("kilitli"));
            foreach (var b in g.GetComponentsInChildren<Button>()) if (b.name != "Nokta_Anahtar") { yield return Bas(b, b.name); } Kontrol("çevredeki nesneler incelenebiliyor, kapı kapalı kalıyor", !g.Opened && !g.HasKey);
            g.ShowHint(); Kontrol("ipucu askıyı gösteriyor", g.HintShown && g.Feedback.Contains("askı")); yield return .3f; yield return Bekle(() => g.transform.Find("Ust").GetComponent<CanvasGroup>().alpha == 0, "başlığın silinmesi", 3); Kontrol("başlık silinip saati açıkta bırakıyor", g.transform.Find("Ust").GetComponent<CanvasGroup>().alpha == 0); yield return Foto("ev_ipucu"); yield return Bas(N("Anahtar"), "anahtar"); Kontrol("anahtar alınıyor", g.HasKey); yield return .3f; yield return Foto("ev_anahtar"); yield return Bas(N("Soldaki kapı"), "soldaki kapı"); Kontrol("anahtarla kapı açılıyor", g.Opened);
        }
        static IEnumerator Tablo(JigsawGame g)
        {
            yield return .4f; Vector2 Nokta(JigsawPiece p, Vector2 yer) => RectTransformUtility.WorldToScreenPoint(Ekran(), p.transform.parent.TransformPoint(yer)); yield return Foto("tablo");
            Kontrol($"yapboz {g.Pieces.Count} parça, hepsi çerçevenin dışında başlıyor", g.Pieces.Count == 12 && g.Pieces.All(p => !p.Locked && p.Rect.anchoredPosition.x < -250));
            IEnumerator Surukle(JigsawPiece p, Vector2 hedef)
            {
                var e = new PointerEventData(EventSystem.current) { position = Nokta(p, p.Rect.anchoredPosition), button = PointerEventData.InputButton.Left }; var l = new List<RaycastResult>(); EventSystem.current.RaycastAll(e, l);
                if (l.Count == 0 || l[0].gameObject != p.gameObject) { Kontrol($"{p.name} tutulabiliyor (üstte: {(l.Count > 0 ? l[0].gameObject.name : "yok")})", false); yield break; }
                e.pointerPressRaycast = e.pointerCurrentRaycast = l[0]; ExecuteEvents.Execute(p.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(p.gameObject, e, ExecuteEvents.beginDragHandler); var b = e.position; var h = Nokta(p, hedef);
                for (int i = 1; i <= 4; i++) { e.position = Vector2.Lerp(b, h, i / 4f); ExecuteEvents.Execute(p.gameObject, e, ExecuteEvents.dragHandler); yield return null; } ExecuteEvents.Execute(p.gameObject, e, ExecuteEvents.endDragHandler); yield return null;
            }
            var ilk = g.Pieces[0]; var eski = ilk.Rect.anchoredPosition; yield return Surukle(ilk, g.Pieces[11].Home); Kontrol("yanlış yere bırakılan parça oturmuyor", !ilk.Locked && g.Placed == 0); yield return Surukle(ilk, eski);
            yield return Surukle(ilk, ilk.Home + new Vector2(30, -25)); Kontrol("yaklaşan parça tam yerine oturuyor", ilk.Locked && g.Placed == 1 && ilk.Rect.anchoredPosition == ilk.Home);
            foreach (var p in g.Pieces.Skip(1)) { yield return Surukle(p, p.Home + new Vector2(-20, 20)); if (g.Placed == 6) yield return Foto("tablo_yarim"); }
            Kontrol($"yapboz sürükleyerek tamamlanıyor ({g.Placed}/12)", g.Solved); yield return Bekle(() => g.GetComponentsInChildren<Button>().Any(b => b.name == "Devam"), "tablo Devam"); yield return .3f; yield return Foto("tablo_cozuldu"); yield return Bas(g.GetComponentsInChildren<Button>().First(b => b.name == "Devam"), "tablo Devam"); yield return null;
        }
        static IEnumerator Yol(RouteMapGame g)
        {
            yield return null; Button Durak(string ad) => g.GetComponentsInChildren<Button>().First(b => b.GetComponentInChildren<TMP_Text>().text == ad);
            yield return Bas(Durak("Yol A"), "Yol A"); Kontrol("yanlış yolda uyarı var", g.WrongCount == 1 && g.Feedback.Contains("kapalı")); yield return Bekle(() => !g.Busy, "geri dönüş"); Kontrol("yanlış yoldan geri dönülüyor", g.Current == 0); yield return Foto("mini_sincap");
            yield return Bas(Durak("Yol B"), "Yol B"); yield return Bas(Durak("Yol D"), "Yol D"); yield return Bas(Durak("Sincabın evi"), "Sincabın evi"); Kontrol("doğru yolla eve varılıyor", g.Arrived); yield return Foto("mini_sincap_son"); yield return Bas(Durak("Devam"), "sincap Devam"); yield return null;
        }
        /// <summary>Dilek Ağacı: gerçek fare tıklamasıyla köpük patlatır, kurdelenin uçuşundan kareler alır.</summary>
        static IEnumerator Dilek()
        {
            yield return Bekle(() => SceneManager.GetSceneByName("DilekAgaci").isLoaded && !Ad("Karartma").GetComponent<CanvasGroup>().blocksRaycasts, "Dilek Ağacı sahnesi"); yield return Foto("dilek_1"); var kok = SceneManager.GetSceneByName("DilekAgaci").GetRootGameObjects();
            var ayar = InputSystem.settings; var e1 = ayar.editorInputBehaviorInPlayMode; var e2 = ayar.backgroundBehavior; ayar.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; ayar.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var fare = InputSystem.AddDevice<Mouse>(); fare.MakeCurrent();
            var hepsi = kok.SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>()).Where(r => r.name == "Gorsel").ToDictionary(r => r.transform.parent.name); int patladi = 0;
            foreach (var ad in new[] { "Kopuk_06", "Kopuk_16", "Kopuk_53" })
            {
                Vector2 p = Camera.main.WorldToScreenPoint(hepsi[ad].transform.parent.position); InputSystem.QueueStateEvent(fare, new MouseState { position = p }); yield return null; InputSystem.QueueStateEvent(fare, new MouseState { position = p }.WithButton(MouseButton.Left)); yield return null; yield return null;
                if (!hepsi[ad].enabled) patladi++; if (ad == "Kopuk_06") { yield return .07f; yield return Foto("dilek_patlama"); } InputSystem.QueueStateEvent(fare, new MouseState { position = p }); yield return .15f;
            }
            Kontrol($"tıklanan köpükler patlıyor ({patladi}/3)", patladi == 3); Kontrol("tıklanmayan köpükler duruyor", hepsi.Values.Count(r => r.enabled) == hepsi.Count - 3); yield return Foto("dilek_2");
            var cut = Bul<CutscenePlayer>(); Kontrol("ana kurdele oyuncuyu bekliyor", cut.Sequence && cut.Sequence.NeedsPlayer); int acilan = 0; var dt = Ad("AniPenceresi").GetComponentInParent<Canvas>(true).rootCanvas; int ds = dt.sortingOrder; dt.sortingOrder = 2000; /* fotoğrafta tuval kameraya çizilir, köpüklerin önünde kalsın */ yield return Foto("dilek_isaretler"); foreach (var ad in new[] { "A", "F", "G" })
            {
                yield return Bas("Isaretler/Ani_" + ad); yield return .3f; var pen = Ad("AniPenceresi"); var yz = pen.transform.Find("Pencere/Metin").GetComponent<TMP_Text>(); yz.ForceMeshUpdate(); if (pen.activeSelf && yz.text.Length > 20 && yz.preferredHeight <= 200 && Dil.Var(Dil.Kaynak(yz))) acilan++; yield return Foto("dilek_ani_" + ad); yield return Bas("AniPenceresi/Pencere/Kapat"); yield return .2f; if (pen.activeSelf) acilan = -9;
            }
            Kontrol($"kurdelelere tıklayınca anılar açılıp kapanıyor ({acilan}/3)", acilan == 3); yield return Bas("Isaretler/Ani_C"); dt.sortingOrder = ds; yield return Bekle(() => cut.IsVideoPlaying, "nar anısı videosu", 20); double nv = 0; bool nf = false; while (cut.IsVideoPlaying) { nv = System.Math.Max(nv, cut.VideoTime); if (!nf && cut.VideoTime > 3) { nf = true; yield return Foto("dilek_ani_C"); } yield return null; }
            yield return Bekle(() => cut.Sequence.NeedsPlayer, "ağaca dönüş"); yield return 1f; Kontrol($"nar anısı oynayıp ağaca dönüyor ({nv:F1} sn)", nv > 9 && !cut.VideoFailed && !cut.Sequence.Finished && !cut.CanContinue); dt.sortingOrder = 2000; yield return Foto("dilek_donus"); yield return Bas("Isaretler/AnaKurdele"); Kontrol("yıldızlı kurdeleye dokununca hikâye sürüyor", !cut.Sequence.NeedsPlayer);
            var sek = kok.SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>()).First(m => m.GetType().Name == "AgacSekans"); float Z() => (float)sek.GetType().GetProperty("Zaman").GetValue(sek); int f = 2; foreach (float an in new[] { 5.6f, 7.4f, 9f, 10.2f, 11f }) { yield return Bekle(() => Z() >= an, "kurdele " + an); yield return Foto("dilek_" + ++f); }
            Kontrol("patlayan köpükler yeniden büyüyor", hepsi.Values.All(r => r.enabled)); InputSystem.RemoveDevice(fare); ayar.editorInputBehaviorInPlayMode = e1; ayar.backgroundBehavior = e2;
        }
        /// <summary>Lethe Gölü gerçek fare ve klavye girdisiyle baştan sona oynanır: çiftler eşleştirilir, taşlardan geçide atlanır.</summary>
        static IEnumerator Lethe()
        {
            yield return Bekle(() => SceneManager.GetSceneByName("LetheGolu").isLoaded && LetheYoneticisi.Ornek && !Ad("Karartma").GetComponent<CanvasGroup>().blocksRaycasts, "Lethe sahnesi"); yield return 1.5f; var y = LetheYoneticisi.Ornek;
            var ayar = InputSystem.settings; var e1 = ayar.editorInputBehaviorInPlayMode; var e2 = ayar.backgroundBehavior; ayar.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; ayar.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var fare = InputSystem.AddDevice<Mouse>(); fare.MakeCurrent(); var tus = InputSystem.AddDevice<Keyboard>(); tus.MakeCurrent();
            IEnumerator Tikla(Vector2 d) { var p = Girdi.DunyadanEkrana(d); InputSystem.QueueStateEvent(fare, new MouseState { position = p }); yield return null; yield return null; InputSystem.QueueStateEvent(fare, new MouseState { position = p }.WithButton(MouseButton.Left)); yield return null; yield return null; InputSystem.QueueStateEvent(fare, new MouseState { position = p }); yield return null; yield return null; }
            yield return Foto("lethe_1"); yield return Tikla(new Vector2(2, 2)); yield return Bekle(() => y.Durum == LetheDurumu.SembolGosterme, "Lethe başlangıcı", 5); yield return 2.5f; yield return Foto("lethe_2"); yield return Bekle(() => y.hafiza.Acik, "hafıza oyunu", 15); var m = y.hafiza.Mantik;
            foreach (var cift in y.hafiza.taslar.GroupBy(t => m.Sembol(t.no)).ToArray()) { foreach (var t in cift) { yield return Tikla(t.tiklamaAlani.bounds.center); yield return .15f; } if (m.EslesenCift == 3) yield return Foto("lethe_3"); }
            Kontrol($"Lethe'de bütün çiftler eşleşti ({m.EslesenCift}/6)", m.Tamamlandi); yield return Bekle(() => y.Durum == LetheDurumu.Gecis, "taş yolunun açılması", 20); yield return Foto("lethe_4"); var gecit = Object.FindFirstObjectByType<HedefGecidi>().gecitOnu; var gorulenDurak = new HashSet<Durak> { y.nora.bulundugu }; var bak = new Queue<Durak>(gorulenDurak); while (bak.Count > 0) foreach (var k in bak.Dequeue().komsular) if (gorulenDurak.Add(k)) bak.Enqueue(k);
            var hedef = gorulenDurak.Where(d => d.kara).OrderBy(d => Vector2.Distance(d.Nokta, gecit.Nokta)).First(); Kontrol("göl kıyısında su sesi var", Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a => a.isPlaying && a.clip && a.clip.name == "Lethe_Su")); int adim = 0;
            Key[][] yonler = { new[] { Key.D }, new[] { Key.D, Key.W }, new[] { Key.W }, new[] { Key.W, Key.A }, new[] { Key.A }, new[] { Key.A, Key.S }, new[] { Key.S }, new[] { Key.S, Key.D } }; Vector2 Y(int i) => new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4));
            while (y.Durum == LetheDurumu.Gecis && adim++ < 30)
            {   // klavyeyle gidilebilen en kısa yol
                var ilk = new Dictionary<Durak, int> { [y.nora.bulundugu] = -1 }; var kuyruk = new Queue<Durak>(); kuyruk.Enqueue(y.nora.bulundugu); while (kuyruk.Count > 0 && !ilk.ContainsKey(hedef)) { var d = kuyruk.Dequeue(); for (int i = 0; i < 8; i++) { var k = d.Sec(Y(i)); if (k && !ilk.ContainsKey(k)) { ilk[k] = ilk[d] < 0 ? i : ilk[d]; kuyruk.Enqueue(k); } } }
                if (!ilk.TryGetValue(hedef, out int yon) || yon < 0) break; InputSystem.QueueStateEvent(tus, new KeyboardState(yonler[yon])); yield return Bekle(() => y.nora.Hareketli, "Nora'nın atlaması", 3); InputSystem.QueueStateEvent(tus, new KeyboardState()); if (adim == 4) yield return Foto("lethe_5"); yield return Bekle(() => !y.nora.Hareketli, "taşa konma", 4);
            }
            yield return Bekle(() => y.Durum >= LetheDurumu.Varis, "geçide varış", 5); Kontrol($"Nora taşlardan geçide vardı ({y.nora.AtlamaSayisi} atlayış)", y.Durum >= LetheDurumu.Varis && y.nora.AtlamaSayisi >= 3); InputSystem.RemoveDevice(fare); InputSystem.RemoveDevice(tus); ayar.editorInputBehaviorInPlayMode = e1; ayar.backgroundBehavior = e2;
        }
        static IEnumerator Yon(DirectionGame g)
        {
            yield return .3f; Button B(string ad) => g.GetComponentsInChildren<Button>().First(b => b.name == ad); Kontrol("yol ayrımında yön soruluyor, üç obje var", g.Choosing && g.GetComponentsInChildren<Button>().Count(b => b.name.StartsWith("Secenek_")) == 3); yield return Foto("yon_secimi");
            yield return Bas(B("Secenek_Anahtar"), "anahtar"); Kontrol("anahtar yanlış: Nora o yolda ilerliyor", g.Choosing && g.WrongChoices == 1 && g.Walking); yield return 1.2f; yield return Foto("yon_yuruyus"); yield return Bekle(() => g.Feedback.Length > 0, "göçen yol yazısı", 5); Kontrol("yolun göçtüğü söyleniyor", g.Feedback.Contains("göçtüğünü")); yield return Foto("yon_yanlis"); yield return Bekle(() => !g.Walking, "geri dönüş", 8); yield return Bas(B("Secenek_Kurdele"), "kurdele"); Kontrol("kurdele yanlış", g.Choosing && g.WrongChoices == 2); yield return Bekle(() => !g.Walking, "geri dönüş", 8);
            yield return Bas(B("Secenek_Saat"), "saat"); Kontrol("saat doğru seçim", !g.Choosing); yield return Bekle(() => !g, "yön seçiminin kapanması");
        }
        /// <summary>Kendi süresi olan hazır sahneyi sonuna kadar izler: gereken tıklamayı yapar, belirli saniyelerde görüntü alır, gerekiyorsa Devam'a basar.</summary>
        static IEnumerator Sahne(CutscenePlayer cu, StoryNode n, string no)
        {
            yield return Bekle(() => cu.Sequence || cu.CanContinue, "sahne açılışı " + n.cutsceneScene); var q = cu.Sequence; if (!q) yield break; bool bekler = q.WaitForPlayer, dugme = false, tik = false; double b0 = EditorApplication.timeSinceStartup; int f = 0; float ara = n.cutsceneScene == "VN_KusMektup" ? .9f : n.cutsceneScene == "IkinciEvrenTanitim" ? 4.5f : 2.2f;
            while (q && !q.Finished && EditorApplication.timeSinceStartup - b0 < 70) { dugme |= cu.CanContinue; if (q.NeedsPlayer) { if (!tik) { tik = true; yield return 1f; yield return Foto("sahne_" + no + "_tik"); } q.ActForPlayer(); } if (EditorApplication.timeSinceStartup - b0 > (f + 1) * ara && f < 12) yield return Foto("sahne_" + no + "_" + ++f); yield return null; }
            Kontrol($"{n.cutsceneScene} sonuna kadar oynadı ({EditorApplication.timeSinceStartup - b0:F0} sn)", EditorApplication.timeSinceStartup - b0 < 70 && !dugme); if (no == "07") Kontrol("mektupta mühre tıklanması bekleniyor", tik);
            if (bekler) { yield return Bekle(() => cu.CanContinue, "Devam düğmesi"); yield return .3f; yield return Foto("sahne_" + no + "_son"); if (n.cutsceneScene == "LetterIntroduction") MektupMetni(no); yield return Bas("Devam"); }
            yield return Bekle(() => !cu.IsPlaying || Bul<StoryManager>().Node != n, n.cutsceneScene + " dönüşü"); Kontrol(n.cutsceneScene + " kapandı", !SceneManager.GetSceneByName(n.cutsceneScene).isLoaded);
        }
        static IEnumerator Saat(ClockCodeGame g)
        {
            yield return null; Button B(string ad) => g.GetComponentsInChildren<Button>().First(b => b.name == ad); foreach (char c in "1234") yield return Bas(B("Rakam_" + c), "rakam " + c); yield return Bas(B("Onayla"), "Onayla"); Kontrol("yanlış şifrede geri bildirim var", g.WrongCount == 1 && !g.Opened && g.Feedback.Length > 0); yield return .5f;
            foreach (char c in "0859") yield return Bas(B("Rakam_" + c), "rakam " + c); yield return Foto("mini_saat"); yield return Bas(B("Onayla"), "Onayla"); Kontrol("08:59 şifresi yolu açıyor", g.Opened); yield return Bas(B("Devam"), "saat Devam"); yield return null;
        }
        static IEnumerator Puzzle(MemoryPuzzleGame g)
        {
            yield return null; yield return Foto("mini_puzzle"); RawImage[] P() => g.GetComponentsInChildren<RawImage>();
            for (int i = 0; i < g.Order.Length; i++) if (g.Order[i] != i) { int j = Array.IndexOf(g.Order, i); yield return Bas(P()[i], "parça " + i); yield return Bas(P()[j], "parça " + j); }
            Kontrol("puzzle tamamlanabiliyor", g.Solved); yield return Bekle(() => g.CanContinue, "anı sahnesi"); yield return Foto("mini_puzzle_ani"); yield return Bas(g.GetComponentsInChildren<Button>().First(b => b.name == "Devam"), "anı Devam"); yield return null;
        }
    }
}
