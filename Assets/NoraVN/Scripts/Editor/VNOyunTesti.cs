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
            string k = Path.Combine(Cikti, "test-kayit"); if (Directory.Exists(k)) Directory.Delete(k, true); Directory.CreateDirectory(k);
            SessionState.SetBool(Anahtar, true); EditorSceneManager.OpenScene(VNYol.Menu); Bagla(); EditorApplication.EnterPlaymode();
        }
        static void Bagla()
        {
            SaveManager.FolderOverride = Path.Combine(Cikti, "test-kayit"); bas = EditorApplication.timeSinceStartup; EditorApplication.update += Adim;
            Application.logMessageReceived += (m, s, t) => { if (!(s ?? "").Contains("UnityEditor.Search") && (t == LogType.Error || t == LogType.Exception || t == LogType.Assert || (t == LogType.Warning && m.Contains("[NoraVN]")))) konsol.Add(m); };
        }
        static void Adim()
        {
            if (EditorApplication.timeSinceStartup - bas > 1500) { Kontrol("süre sınırı (1500 sn)", false); Son(); return; }
            if (!EditorApplication.isPlaying) return; if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            if (is_.Count == 0) is_.Push(Senaryo()); if (EditorApplication.timeSinceStartup < bekle) return;
            try
            {
                var e = is_.Peek(); if (!e.MoveNext()) { is_.Pop(); if (is_.Count == 0) Son(); return; }
                if (e.Current is IEnumerator alt) is_.Push(alt); else if (e.Current is float sn) bekle = EditorApplication.timeSinceStartup + sn;
            }
            catch (Exception x) { Kontrol("test durdu: " + x, false); Son(); }
        }
        static void Son()
        {
            EditorApplication.update -= Adim; SessionState.SetBool(Anahtar, false); Kontrol($"Console'da hata yok ({konsol.Count})", konsol.Count == 0); foreach (var k in konsol) rapor.AppendLine("   konsol: " + k);
            rapor.AppendLine($"SONUÇ: {gecen} geçti, {hata} kaldı"); File.WriteAllText(Path.Combine(Cikti, "test_raporu.txt"), rapor.ToString()); Debug.Log("[NoraVN.Test]\n" + rapor); EditorApplication.Exit(hata == 0 ? 0 : 2);
        }
        static void Kontrol(string ad, bool ok) { rapor.AppendLine((ok ? "GEÇTİ  " : "KALDI  ") + ad); if (ok) gecen++; else hata++; }
        static T Bul<T>() where T : Object => Object.FindFirstObjectByType<T>();
        static GameObject Ad(string yol) { foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var t = c.transform.Find(yol); if (t) return t.gameObject; } return null; }

        /// <summary>Tuvalleri 1920x1080'lik bir dokuya çizdirir (toplu modda ekran yoktur).</summary>
        static Camera Ekran()
        {
            if (!rt) rt = new RenderTexture(1920, 1080, 24); var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c => c.isActiveAndEnabled); if (!cam) return null; cam.targetTexture = rt;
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
            foreach (var n in b.nodes) { for (int i = 0; i < n.lines.Count; i++) { var l = n.lines[i]; float sol = l.speaker && l.speaker.Portrait(l.expression) ? 270 : 90; float h = govde.GetPreferredValues(l.text, kutu.rect.width - sol - 100, 0).y; if (h > yuk) tasan.Add($"{n.id} satır {i + 1} ({h:F0}/{yuk:F0})"); } }
            var m = Bul<StoryManager>() ? Object.FindFirstObjectByType<InspectView>(FindObjectsInactive.Include).transform.Find("NesneMetni/Metin").GetComponent<TMP_Text>() : null;
            foreach (var n in b.nodes) foreach (var s in n.inspectSpots) { float h = m.GetPreferredValues(s.text, 1320, 0).y; if (h > 152) tasan.Add($"{n.id} nesne {s.name} ({h:F0}/152)"); if (s.area.xMin < 0 || s.area.yMin < 0 || s.area.xMax > 1920 || s.area.yMax > 1080) tasan.Add($"{n.id} nesne {s.name}: görselin dışında"); }
            Kontrol($"bütün metinler kutulara sığıyor ({tasan.Count} taşma)", tasan.Count == 0); foreach (var t in tasan) rapor.AppendLine("   " + t);
            Kontrol("oyunda yer tutucu metin kalmadı", !b.nodes.Any(n => n.lines.Any(l => l.text.Contains("[Yer tutucu]")) || n.choices.Any(c => c.text.Contains("[Yer tutucu]")) || n.choicePrompt.Contains("[Yer tutucu]")));
        }
        /// <summary>Fanuslarda büyüteç: nesneye gerçek tıklama, metin, yaklaştıkça yükselen ses.</summary>
        static IEnumerator Fanuslar()
        {
            yield return Bas("HikayeKatmani/Buyutec"); yield return .4f; var v = Bul<InspectView>(); var n = Bul<StoryManager>().Node; Kontrol($"fanuslarda incelenecek nesneler işaretli ({v.MarkerCount})", v.MarkerCount == n.inspectSpots.Count && v.MarkerCount >= 8); yield return Foto("inceleme_fanus_1");
            var isaretler = GameObject.Find("ArkaPlan/Simdiki").transform; foreach (var s in n.inspectSpots.Where(x => x.sound))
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
            yield return Bekle(() => Bul<MainMenu>(), "ana menü"); yield return .5f; Kontrol("kayıt yokken Devam Et kapalı", !Bul<MainMenu>().CanResume); yield return Foto("01_ana_menu");
            yield return Bas("Dugme_2"); Kontrol("ayarlar ana menüden açılıyor", Ad("AyarlarPaneli").activeSelf); yield return Foto("02_ayarlar"); Bul<SettingsPanel>().MusicSlider.value = .35f; yield return Bas("AyarlarPaneli/Pencere/Kapat");
            yield return Bas("Dugme_3"); Kontrol("çıkışta onay soruluyor", Ad("OnayPenceresi").activeSelf); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("Dugme_0");
            // --- yükleme
            yield return Bekle(() => Bul<LoadingScreen>(), "yükleme ekranı"); float once = -1; bool artan = true, gercek = true, foto = false; int ornek = 0; LoadingScreen y;
            while ((y = Bul<LoadingScreen>()) && SceneManager.GetActiveScene().name == "VN_Yukleme") { if (y.Shown < once) artan = false; if (y.Shown > y.Real + .0001f) gercek = false; once = y.Shown; ornek++; if (!foto && y.Shown > .4f) { foto = true; yield return Foto("03_yukleme"); } yield return null; }
            Kontrol($"yükleme yüzdesi geri gitmeden %100'e ulaştı ({ornek} örnek, son {once:P0})", artan && once >= .999f); Kontrol("yüzde gerçek yükleme ilerlemesini aşmadı", gercek);
            // --- ilk düğüm, yazı efekti
            yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<DialogueManager>().IsOpen, "ilk düğüm"); var st = Bul<StoryManager>(); var dl = Bul<DialogueManager>(); var ui = Bul<UIManager>(); var gm = GameManager.Instance;
            Kontrol("hikâye nar ağaçlı köyde başlıyor", st.Node.id == "0a_Koy" && Bul<BackgroundManager>().Current.id == "Koy"); yield return .7f; Kontrol($"yazı harf harf geliyor ({dl.VisibleCharacters}/{dl.FullText.Length})", dl.IsTyping && dl.VisibleCharacters > 0 && dl.VisibleCharacters < dl.FullText.Length);
            yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("ilk tık yazıyı tamamlıyor", !dl.IsTyping && st.Line == 0); yield return Foto("04_koy"); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("ikinci tık sonraki satıra geçiyor", st.Line == 1);
            yield return SatirGec();
            // --- nar ağacı ve anı
            var cp = Bul<CutscenePlayer>(); yield return Bekle(() => cp.CanContinue, "nar ağacı sahnesi", 40); Kontrol("nar ağacı sahnesi oynuyor", SceneManager.GetSceneByName("NarAgaci").isLoaded); var nar = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "PomegranateDrop"); string ndr = nar.GetType().GetProperty("CurrentState").GetValue(nar).ToString(); Kontrol($"Devam görünmeden önce nar düştü ({ndr})", ndr == "Rolling" || ndr == "Resting"); yield return Foto("hazir_sahne_nar"); yield return Bas("Devam"); yield return Bekle(() => !cp.IsPlaying, "nar sahnesinden dönüş"); Kontrol("nar sahnesi kapandı", SceneManager.sceneCount == 1);
            yield return Bekle(() => dl.IsOpen, "nar ağacı metni"); yield return SatirGec(); yield return Bekle(() => st.Node.id == "0c_NarAnisi" && cp.IsVideoPlaying, "nar anısı videosu", 20); Kontrol("nar anısı videosu nar ağacından hemen sonra başlıyor", cp.IsVideoPlaying && !dl.IsOpen);
            double nv = 0; int nk = 0; double ns = EditorApplication.timeSinceStartup + 30; while (cp.IsVideoPlaying && EditorApplication.timeSinceStartup < ns) { nv = System.Math.Max(nv, cp.VideoTime); if (nk < 2 && cp.VideoTime > 2 + nk * 4) yield return Foto("nar_videosu_" + ++nk); yield return null; }
            Kontrol($"nar anısı videosu sonuna kadar oynadı ({nv:F1} sn)", nv > 9 && !cp.VideoFailed); yield return Bekle(() => dl.IsOpen, "nar anısı metni"); Kontrol("videodan sonra anlatım gerçek görselle geliyor", !Bul<BackgroundManager>().Current.placeholder); yield return 1.3f; yield return Foto("nar_anisi"); yield return DugumGec("0c");
            yield return Bekle(() => st.Node.id == "00a_EvKoridor" && dl.IsOpen, "koridor"); Tasma(gm.Config.chapters[0]); yield return DugumGec("00a");
            // --- ev: anahtar ve tablo
            var mo = Bul<MinigameManager>(); yield return Bekle(() => mo.Active is SearchRoomGame, "koridor oyunu"); yield return Koridor((SearchRoomGame)mo.Active); yield return Bekle(() => st.Node.id.StartsWith("00b"), "oda"); Kontrol("kapıdan sonra gerçek tablo odası açılıyor", Bul<BackgroundManager>().Current.id == "TabloOdasi" && !Bul<BackgroundManager>().Current.placeholder); yield return SatirGec(); yield return 1.5f; yield return Foto("ev_tablo_odasi"); yield return DugumGec("00b"); yield return Bekle(() => mo.Active is JigsawGame, "tablo oyunu"); yield return Tablo((JigsawGame)mo.Active);
            yield return Bekle(() => st.Node.id.StartsWith("00c"), "çatı katı"); Kontrol("tablodan sonra çatı katı açılıyor", Bul<BackgroundManager>().Current.id == "CatiKati"); yield return Bekle(() => dl.IsOpen, "çatı katı metni"); yield return 1.2f; yield return Foto("ev_cati_kati"); yield return DugumGec("00c_"); yield return Bekle(() => st.Node.id == "00c1_SaatiAlma" && dl.IsOpen, "saatin alınması"); Kontrol("saat alınınca yerde görünmüyor", Bul<BackgroundManager>().Current.id == "CatiKatiSaatsiz"); for (int i = 0; i < 3; i++) yield return SatirGec(); yield return 1.5f; Kontrol("elde tutulan saat yakından görünüyor", st.Line == 3 && st.Node.lines[st.Line].card && st.Node.lines[st.Line].text.Contains("08.59")); yield return Foto("saat_elde"); yield return DugumGec("00c");
            var dp = Bul<CutscenePlayer>(); yield return Bekle(() => Bul<FallSequence>(), "düşüş sahnesi"); var du = Bul<FallSequence>(); float enCok = 0, sakin = 0; int kare = 0; float[] an = { 2.9f, 3.2f, 4.36f, 4.8f, 5.6f, 7.2f, 8.28f }; double dsn = EditorApplication.timeSinceStartup + 60; bool dugme = false;
            while (du && !du.Finished && EditorApplication.timeSinceStartup < dsn) { if (du.Clock < 3.2f) sakin = Mathf.Max(sakin, du.ShakeAmount); enCok = Mathf.Max(enCok, du.ShakeAmount); dugme |= dp.CanContinue; if (kare < an.Length && du.Clock >= an[kare]) { float eski = Time.timeScale; Time.timeScale = 0; yield return Foto("dusus_" + ++kare); Time.timeScale = eski; } yield return null; }
            Kontrol("düşüşten önce ekran sakin", sakin < 1); Kontrol($"darbede ekran sarsılıyor (en çok {enCok:F0} piksel)", enCok > 30); Kontrol("iki darbe var: tahta kırılması ve çarpma", !du || du.ImpactCount == 2); Kontrol("düşüş kendiliğinden ilerliyor, Devam düğmesi yok", !dugme); yield return Bekle(() => !dp.IsPlaying, "düşüşten dönüş"); Kontrol("düşüş sahnesi kapandı", SceneManager.sceneCount == 1);
            yield return Bekle(() => st.Node.id.StartsWith("01"), "1. düğüm"); Kontrol("çatı katından sonra ikinci evren köprüde başlıyor", Bul<BackgroundManager>().Current.id == "Kopru"); yield return DugumGec("01"); yield return Bekle(() => st.Node.id.StartsWith("02") && dl.IsOpen, "2. düğüm"); yield return SatirGec(); yield return 1.2f; Kontrol("köprüde Nova ve ikinci Nora yok", Bul<CharacterManager>().VisibleCount == 0 && !Bul<CharacterManager>().IsVisible(gm.Config.characters[0])); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); yield return Foto("05_nora_konusuyor");
            // --- büyüteç
            yield return Bas("HikayeKatmani/Buyutec"); yield return .4f; var hg = Ad("HikayeKatmani").GetComponent<CanvasGroup>(); Kontrol("büyüteç diyaloğu ve karakterleri gizliyor", ui.Inspecting && hg.alpha == 0); int satir = st.Line; dl.Advance(); Kontrol("büyüteçte hikâye ilerlemiyor", st.Line == satir);
            Bul<BackgroundManager>().ZoomBy(.6f); yield return .6f; yield return Foto("06_buyutec"); yield return Bas("Inceleme/GeriDon"); Kontrol("geri dönünce diyalog geliyor", !ui.Inspecting && hg.alpha == 1); yield return .5f;
            // --- üst menü
            yield return Bas("UstMenu/MenuDugmesi"); yield return Foto("07_ust_menu"); dl.Advance(); Kontrol("menü açıkken hikâye duruyor", st.Line == satir && ui.Blocked);
            yield return Bas("UstMenu/MenuListesi/Secenek_0"); Kontrol("karakter profili açılıyor", Ad("ProfilPaneli").activeSelf); yield return Foto("08_profil"); Bul<ProfilePanel>().Show(gm.Config.characters[3]); yield return Foto("08b_profil_baba"); Bul<ProfilePanel>().Show(gm.Config.characters[2]); yield return Foto("08c_profil_anne"); yield return Bas("ProfilPaneli/Pencere/Kapat");
            yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_4"); Kontrol("oyundan çıkışta onay soruluyor", Ad("OnayPenceresi").activeSelf); yield return Foto("09_cikis_onayi"); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_2"); Kontrol("ayarlar oyunda açılıyor", Ad("AyarlarPaneli").activeSelf); yield return Bas("AyarlarPaneli/Pencere/Kapat");
            // --- seçim ve puan
            yield return DugumGec("02"); var ch = Bul<ChoiceManager>(); yield return Bekle(() => ch.IsOpen, "seçenekler"); Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0].onClick.Invoke(); Kontrol("seçenek açılır açılmaz gelen tık seçim yapmıyor", ch.IsOpen); Kontrol("iki seçenek görünüyor", ch.Count == 2); yield return .4f; yield return Foto("10_secenek"); int onceP = gm.Stats.Total(gm.Config);
            yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0], "1. seçenek"); Kontrol("seçim puan kazandırıyor", gm.Stats.Total(gm.Config) == onceP + 1); Kontrol("önemli karar kayda geçiyor", gm.Save.Current.decisions.Exists(d => d.key == "kopru_karari"));
            yield return Bekle(() => st.Node.id.StartsWith("03"), "3. düğüm"); yield return .4f; yield return SatirGec(); yield return 1f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("köprü cini kendi görseli ve portresiyle sahnede", st.Node.lines[st.Line].speaker.id == "KopruBekcisi" && !st.Node.lines[st.Line].speaker.placeholder && st.Node.lines[st.Line].speaker.expressions.Count == 4); Kontrol("bekçi sahneye tek başına giriyor, ikinci Nora yok", Bul<CharacterManager>().VisibleCount == 1 && !Bul<CharacterManager>().IsVisible(gm.Config.characters[0])); Kontrol("özellik adları Cesaret, Şefkat, Hafıza", string.Join(",", gm.Config.stats.Select(s => s.displayName)) == "Cesaret,Şefkat,Hafıza"); yield return Foto("11_bekci");
            yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_1"); yield return .2f; yield return Foto("12_puanlar"); yield return Bas("PuanPaneli/Pencere/Kapat");
            // --- ana menüye dön, devam et
            int l0 = st.Line, p0 = gm.Stats.Total(gm.Config); yield return Bas("UstMenu/MenuDugmesi"); yield return Bas("UstMenu/MenuListesi/Secenek_3"); yield return Bas("OnayPenceresi/Pencere/Evet"); yield return Bekle(() => Bul<MainMenu>(), "ana menüye dönüş"); yield return .4f;
            Kontrol("kayıt varken Devam Et açık", Bul<MainMenu>().CanResume); gm.Stats.ResetAll(gm.Config); yield return Bas("Dugme_0"); Kontrol("kayıt varken yeni oyun uyarı veriyor", Ad("OnayPenceresi").activeSelf); yield return Bas("OnayPenceresi/Pencere/Vazgec"); yield return Bas("Dugme_1"); yield return Bekle(() => Bul<StoryManager>() && Bul<StoryManager>().Node && Bul<DialogueManager>().IsOpen, "devam et");
            st = Bul<StoryManager>(); dl = Bul<DialogueManager>(); Kontrol($"Devam Et aynı düğüm ve satırdan açılıyor ({st.Node.id}, satır {st.Line + 1})", st.Node.id.StartsWith("03") && st.Line == l0); Kontrol("puanlar kayıttan geliyor", gm.Stats.Total(gm.Config) == p0); Kontrol("sahnedeki karakterler geri geliyor", Bul<CharacterManager>().VisibleCount == 1); Kontrol("tek sistem nesnesi var", Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length == 1);
            // --- bölümün kalanı
            var gorulen = new HashSet<string> { "0a", "0b", "0c", "00a", "00b", "00c", "00c1", "00d", "01", "02", "03" }; var noraK = gm.Config.characters[0]; bool anneGeldi = false, novaErken = false; var novaK = gm.Config.characters[1]; var cekilen = new HashSet<string>(); double sinir = EditorApplication.timeSinceStartup + 900; var cu = Bul<CutscenePlayer>(); var mg = Bul<MinigameManager>(); ch = Bul<ChoiceManager>(); var son = Ad("BolumSonu");
            while (!son.activeSelf && EditorApplication.timeSinceStartup < sinir)
            {
                string no = st.Node.id.Split('_')[0]; if (gorulen.Add(no)) { if (no == "09") Kontrol("Fanusların ülkesine varmadan 08:59 oynandı", gm.Save.Current.completedMinigames.Contains("YolAyrimi0859")); if (st.Node.background.id == "Kopru") Kontrol("köprüde ikinci Nora yok: olay " + no, !Bul<CharacterManager>().IsVisible(noraK)); }
                if (st.Node.cutsceneScene is "VN_KusMektup" or "LetterIntroduction" or "IkinciEvrenTanitim" or "PocketWatchPrototype" or "LumiLabirent" or "HouseFire" or "YananEv_BirinciKat" or "Mezarlik" or "LetheGolu") { if (cu.IsPlaying) { if (st.Node.cutsceneScene == "LetheGolu") yield return Lethe(); yield return Sahne(cu, st.Node, no); } else if (mg.Active is ClockCodeGame sa) yield return Saat(sa); else if (ch.IsOpen) { Kontrol("yangında üç seçenek var", ch.Count == 3); yield return .5f; yield return Foto("yangin_secenek"); yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[2], "inkâr et"); } else if (dl.IsOpen) yield return SatirGec(); yield return null; continue; }
                if (cu.IsPlaying && st.Node.cutsceneScene == "DilekAgaci" && cekilen.Add("dilek")) yield return Dilek();
                if (cu.IsPlaying && no == "13b" && cekilen.Add("gemi")) { yield return Bekle(() => cu.IsVideoPlaying, "kâğıt gemi videosu", 20); double gv = 0; int gk = 0; while (cu.IsVideoPlaying) { gv = System.Math.Max(gv, cu.VideoTime); if (gk < 2 && cu.VideoTime > 2 + gk * 4) yield return Foto("gemi_videosu_" + ++gk); yield return null; } Kontrol($"seçilen anının videosu sonuna kadar oynadı ({gv:F1} sn)", gv > 9 && !cu.VideoFailed); }
                if (cu.IsPlaying) { yield return Bekle(() => cu.CanContinue || !cu.IsPlaying, "hazır sahne", 50); if (cu.CanContinue) { Kontrol($"hazır sahne oynadı: {st.Node.cutsceneScene}", SceneManager.GetSceneByName(st.Node.cutsceneScene).isLoaded); yield return Foto("hazir_sahne_" + no); yield return Bas("Devam");
                    if (st.Node.memoryVideo) { yield return Bekle(() => cu.IsVideoPlaying, "anı videosu", 20); Kontrol("kurdeleden sonra anı videosu başlıyor", cu.IsVideoPlaying && !cu.CanContinue); double son0 = 0; int vk = 0; double vs = EditorApplication.timeSinceStartup + 30; while (cu.IsVideoPlaying && EditorApplication.timeSinceStartup < vs) { son0 = System.Math.Max(son0, cu.VideoTime); if (vk < 3 && cu.VideoTime > 1.5 + vk * 3.5) yield return Foto("ani_dilek_" + ++vk); yield return null; } Kontrol($"anı videosu sonuna kadar oynadı ({son0:F1} sn)", son0 > st.Node.memoryVideo.length - .6 && !cu.VideoFailed); }
                     yield return Bekle(() => !cu.IsPlaying, "hazır sahneden dönüş", 25); Kontrol("hazır sahne kapandı", SceneManager.sceneCount == 1); } continue; }
                if (mg.Active is RouteMapGame yol) { yield return Yol(yol); continue; } if (mg.Active is DirectionGame yn) { yield return Yon(yn); continue; } if (mg.Active is ClockCodeGame saat) { yield return Saat(saat); continue; } if (mg.Active is MemoryPuzzleGame pz) { yield return Puzzle(pz); continue; }
                if (ch.IsOpen) { yield return .3f; yield return Foto("son_secim"); yield return Bas(Ad("HikayeKatmani/Secenekler/Liste").GetComponentsInChildren<Button>()[0], "anıyı gör"); yield return null; continue; }
                if (no == "15" && Bul<CharacterManager>().IsVisible(gm.Config.characters[2])) anneGeldi = true;
                if (no == "04" && dl.IsOpen && st.Line == 1 && cekilen.Add("pelerin")) { for (int i = 1; i <= 4; i++) { yield return Foto("pelerin_" + i); yield return .35f; } Kontrol("pelerin pırıltıyla giyiliyor, sesi var", st.Node.lines[1].cardFrom && st.Node.lines[1].sound && st.Node.lines[1].card.name.Contains("Pelerin")); }
                if (no == "08" && Bul<CharacterManager>().IsVisible(novaK)) { if (cekilen.Add("nova")) { yield return 1.2f; Kontrol("Nova çeşmede ilk kez görünüyor", !novaErken); yield return Foto("cesme_nova"); } } else if (no != "08") novaErken |= Bul<CharacterManager>().IsVisible(novaK);
                if (dl.IsOpen) { string anah = no + "_" + st.Line; if (no == "09" && st.Node.lines[st.Line].speaker && st.Node.lines[st.Line].speaker.id == "Isimsiz" && cekilen.Add("tempus")) { yield return 1.3f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); Kontrol("Nora ile Tempus karşı karşıya, adı Tempus görünüyor", Bul<CharacterManager>().VisibleCount == 2 && st.Node.lines[st.Line].speaker.displayName == "Tempus"); yield return Foto("dugum_09_isimsiz"); yield return Fanuslar(); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); } else if (string.CompareOrdinal(no, "04") >= 0 && (st.Line == 1 || st.Node.lines.Count - 1 == st.Line) && cekilen.Add(anah)) { yield return 1.3f; if (dl.IsTyping) yield return Bas(Bul<ClickArea>(), "diyalog alanı"); yield return Foto("dugum_" + no + (st.Line == 1 ? "" : "_son")); yield return Bas(Bul<ClickArea>(), "diyalog alanı"); } else if (Ad("GecisCanvas") == null && !cu.IsPlaying) yield return SatirGec(); }
                yield return null;
            }
            Kontrol("yol ayrımı arka planı gerçek görsel", !AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(VNYol.Veri + "/ArkaPlanlar/YolAyrimi.asset").placeholder);
            Kontrol("Lethe Gölü arka planı gerçek görsel", !AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(VNYol.Veri + "/ArkaPlanlar/LetheNehri.asset").placeholder);
            Kontrol($"bütün düğümler oynandı ({gorulen.Count}/36; seçilmeyen iki yangın yolu dışında)", gorulen.Count == 36); Kontrol("sıra doğru: cin, tanıtım, Dilek Ağacı, tavşan, çeşme, kuş, yol ayrımı, cep saati, Lethe, Fanuslar, yangın, kabul, anı, mektup, köprü, hastane, mezarlık", string.Join(" ", gorulen).Contains("04 04b 05a 05 06 06a 08 07a 07 09a 09b 09c 10 10b 09 11a 11 11d 11e 13 13b 12 14 15 16")); Kontrol("bölüm sonu ekranı açıldı", son.activeSelf); Kontrol("anne hastanede konuştu, son sahne mezarlık", Bul<BackgroundManager>().Current.id == "Mezarlik" && anneGeldi); Kontrol("Nova çeşmeden başka yerde görünmedi", !novaErken); Kontrol("çizim ayarı 2B hâline döndü", QualitySettings.renderPipeline && QualitySettings.renderPipeline.name == "UniversalRP"); Kontrol("imleç serbest", Cursor.lockState == CursorLockMode.None && Cursor.visible); yield return .3f; yield return Foto("bolum_sonu");
            var sv = gm.Save.Current; Kontrol($"dört mini oyun tamamlandı olarak kayıtlı ({string.Join(", ", sv.completedMinigames)})", sv.completedMinigames.Count == 4); Kontrol("toplam puan doğru: 2 seçim + 2 mini oyun + labirent = 8", gm.Stats.Total(gm.Config) == 8); Kontrol("kayıt dosyası diskte ve bölüm bitti işaretli", File.ReadAllText(Path.Combine(SaveManager.Folder, "kayit.json")).Contains("\"chapterFinished\": true")); Kontrol("ayar değişikliği dosyada", JsonUtility.FromJson<SettingsData>(File.ReadAllText(Path.Combine(SaveManager.Folder, "ayarlar.json"))).music is > .34f and < .36f);
            yield return Bas("BolumSonu/Pencere/AnaMenu"); yield return Bekle(() => Bul<MainMenu>(), "bölüm sonundan ana menü"); Kontrol("bölüm sonundan ana menüye dönülüyor", Bul<MainMenu>());
        }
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
            if (bekler) { yield return Bekle(() => cu.CanContinue, "Devam düğmesi"); yield return .3f; yield return Foto("sahne_" + no + "_son"); yield return Bas("Devam"); }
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
