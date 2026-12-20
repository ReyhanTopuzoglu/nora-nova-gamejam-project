using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NoraVN.EditorTools
{
    /// <summary>Üç VN sahnesini ve prefab'ları kurar. Hikâye verisine ve projenin diğer sahnelerine dokunmaz.</summary>
    public static class VNSahneKurucu
    {
        [MenuItem("Tools/Nora VN/Sahneleri yeniden kur (elle yapılan sahne ayarlarını siler)")]
        static void MenuKur() { if (EditorUtility.DisplayDialog("Nora VN", "VN_AnaMenu, VN_Yukleme, VN_Oyun sahneleri ve VN prefab'ları yeniden kurulacak. Diyaloglar ve diğer veriler korunur.", "Kur", "Vazgeç") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) HepsiniKur(); }

        public static void HepsiniKur()
        {
            VNFont.Al(); var config = VNVeri.Kur(); VNMiniOyunKurucu.Kur(); Sistemler(config); AnaMenu(); Yukleme(); Oyun(); Dusus(); Kus(); BuildAyari();
            EditorSceneManager.OpenScene(VNYol.Menu); Debug.Log("[NoraVN] Kurulum tamam.");
        }
        public static void RunCommandLine() { HepsiniKur(); EditorApplication.Exit(0); }

        /// <summary>Yalnızca düşüş sahnesini yeniden kurar.</summary>
        public static void DususKur() { Dusus(); BuildAyari(); }
        static void Dusus()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var k = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }; var c = k.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.orthographic = true; k.transform.position = new Vector3(0, 0, -10);
            var tv = UI.Tuval("DususCanvas", 0).transform; var sq = new GameObject("Dusus").AddComponent<FallSequence>(); AudioSource Kaynak(string ad, AudioClip cl = null) { var a = new GameObject(ad).AddComponent<AudioSource>(); a.transform.SetParent(sq.transform); a.playOnAwake = false; a.clip = cl; return a; } AudioClip Ses(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{VNYol.Kok}/Audio/Dusus_{ad}.wav");
            UI.Resim(tv, "Siyah", null, Color.black).rectTransform.Dolu(); var st = UI.Kutu(tv, "Kamera_Sarsintisi").Yer(.5f, .5f, 0, 0, 1920, 1080); var oda = UI.Resim(st, "CatiKati", "Backgrounds/BG_CatiKati", Color.white).rectTransform.Yer(.5f, .5f, 0, 0, 1920, 1080);
            Image Parca(string ad, string sp) { var i = UI.Resim(oda, ad, sp, Color.white); var r = i.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.396f, .571f); r.sizeDelta = new Vector2(480, 280); r.anchoredPosition = new Vector2(700 + 480 * .396f, -(780 + 280 * (1 - .571f))); return i; }
            var ya = Parca("SaatsizZemin", "Cards/DUSUS_Zemin"); var sa = Parca("Saat", "Cards/DUSUS_Saat"); foreach (var i in new[] { ya, sa }) { var r = i.rectTransform; var p = r.anchoredPosition + new Vector2(-960, 540); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = p; }
            var ka = UI.Resim(st, "Bosluk", null, Color.black); ka.rectTransform.Yer(.5f, .5f, 0, 0, 2900, 1900); var gl = UI.Resim(st, "AsagidakiIsik", "Cards/DUSUS_Parilti", Color.white); gl.rectTransform.Yer(.5f, .5f, 0, -620, 2400, 1300); var ac = UI.Resim(st, "YukaridaKalanCati", "Cards/DUSUS_Aciklik", Color.white).rectTransform.Yer(.5f, .5f, 0, 0, 1600, 1200);
            var ci = UI.Kutu(st, "HizCizgileri").Yer(.5f, .5f, 0, 0, 1920, 1080); var cs = UI.Resim(ci, "CizgiSablonu", "Cards/DUSUS_Cizgi", Color.white); cs.rectTransform.Yer(.5f, .5f, 0, 0, 6, 500); var ki = UI.Kutu(st, "Kiymiklar").Yer(.5f, .5f, 0, 0, 1920, 1080);
            var ks = new Image[3]; for (int i = 0; i < 3; i++) { ks[i] = UI.Resim(ki, "KiymikSablonu_" + (i + 1), "Cards/DUSUS_Kiymik" + (i + 1), Color.white); ks[i].rectTransform.Yer(.5f, .5f, 0, 0, ks[i].sprite.rect.width, ks[i].sprite.rect.height); }
            var pa = UI.Resim(tv, "Parlama", null, Color.clear); pa.rectTransform.Dolu();
            UI.Bagla(sq, "stage", st, "room", oda, "watch", sa.rectTransform, "opening", ac, "floorPatch", ya, "dark", ka, "flash", pa, "glow", gl, "streakRoot", ci, "splinterRoot", ki, "streakTemplate", cs, "splinterTemplates", ks, "effects", Kaynak("Efektler"), "wind", Kaynak("Ruzgar", Ses("Ruzgar")),
                "take", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/PH_SFX_Tick.wav"), "creak", Ses("Gicirti"), "crack", Ses("Kirilma"), "hit", Ses("Carpma")); Kaydet(VNYol.Dusus);
        }
        /// <summary>Yalnızca kuşun mektup getirdiği sahneyi yeniden kurar.</summary>
        public static void KusKur() { Kus(); BuildAyari(); }
        static void Kus()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var k = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }; var c = k.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.orthographic = true; k.transform.position = new Vector3(0, 0, -10);
            var tv = UI.Tuval("KusCanvas", 0).transform; var sq = new GameObject("Kus").AddComponent<BirdArrivalSequence>(); AudioSource Kaynak(string ad) { var a = new GameObject(ad).AddComponent<AudioSource>(); a.transform.SetParent(sq.transform); a.playOnAwake = false; return a; } AudioClip Ses(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/HospitalBird/Audio/HB_{ad}.wav");
            UI.Resim(tv, "Siyah", null, Color.black).rectTransform.Dolu(); var st = UI.Kutu(tv, "Sahne").Yer(.5f, .5f, 0, 0, 1920, 1080); var ar = UI.Resim(st, "Cesme", "Backgrounds/BG_Cesme", Color.white).rectTransform.Yer(.5f, .5f, 0, 0, 1920, 1080);
            var uc = UI.Resim(st, "UcanKus", "Cards/KUS_Ucan", Color.white).rectTransform.Yer(.5f, .5f, 0, 0, 1090, 732); var ya = UI.Resim(st, "MektupluKus", "Cards/KUS_Mektuplu", Color.white).rectTransform.Yer(.5f, .5f, 0, 0, 1800, 1020); ya.pivot = Vector2.zero;
            var su = Kaynak("Su"); su.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NovaCesme/Audio/Nova_Water_Stream_Loop.wav"); su.loop = true; su.volume = .3f;
            UI.Bagla(sq, "stage", st, "background", ar, "flying", uc, "near", ya, "effects", Kaynak("Efektler"), "water", su, "farCall", Ses("Bird_Call_01"), "nearCall", Ses("Bird_Call_02"), "fold", Ses("Wing_Fold"), "flaps", new[] { Ses("Wing_Flap_01"), Ses("Wing_Flap_02"), Ses("Wing_Flap_03"), Ses("Wing_Flap_04") }); Kaydet(VNYol.Kus);
        }
        static void BuildAyari()
        {
            var eski = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(VNYol.Sahneler)).ToList();
            var l = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(VNYol.Menu, true), new EditorBuildSettingsScene(VNYol.Yukleme, true), new EditorBuildSettingsScene(VNYol.Oyun, true), new EditorBuildSettingsScene(VNYol.Dusus, true), new EditorBuildSettingsScene(VNYol.Kus, true) }; l.AddRange(eski); EditorBuildSettings.scenes = l.ToArray();
        }
        static void Sistemler(GameConfig config)
        {
            var g = new GameObject("VN_Sistemler"); g.AddComponent<SaveManager>(); g.AddComponent<PlayerStatsManager>(); g.AddComponent<AudioManager>(); UI.Bagla(g.AddComponent<GameManager>(), "config", config);
            PrefabUtility.SaveAsPrefabAsset(g, VNYol.Prefab + "/VN_Sistemler.prefab"); Object.DestroyImmediate(g);
        }
        static GameObject YeniSahne()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VNYol.Prefab + "/VN_Sistemler.prefab"));
            var k = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }; var c = k.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.orthographic = true; k.transform.position = new Vector3(0, 0, -10);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); return k;
        }
        static void Kaydet(string yol) => EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), yol);
        static Image TamEkran(Transform ust, string ad, string sprite)
        {
            var i = UI.Resim(ust, ad, sprite, Color.white); var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); var f = i.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = 16f / 9; return i;
        }
        static Image Golge(Transform ust, string ad, Vector2 min, Vector2 max, float alfa, bool yatay = false)
        {
            var i = UI.Resim(ust, ad, yatay ? "UI/UI_GecisYatay" : "UI/UI_Gecis", UI.A(UI.Koyu, alfa)); i.rectTransform.anchorMin = min; i.rectTransform.anchorMax = max; i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero; return i;
        }

        // ------------------------------------------------------------------ ortak paneller
        static SettingsPanel Ayarlar(Transform ust)
        {
            var p = UI.Pencere(ust, "AyarlarPaneli", "Ayarlar", 900, 700, out var kok); var s = kok.AddComponent<SettingsPanel>(); var k = new Slider[4]; string[] ad = { "Ana ses", "Müzik", "Efektler", "Yazı hızı" };
            for (int i = 0; i < 4; i++) { UI.Metin(p, "Ad_" + i, ad[i], 36, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 90, -150 - i * 84, 260, 50); k[i] = UI.Kaydirici(p, "Kaydirici_" + i, i == 3 ? 15 : 0, i == 3 ? 100 : 1); ((RectTransform)k[i].transform).Yer(1, 1, -90, -158 - i * 84, 440, 36); }
            UI.Metin(p, "Ad_Tam", "Tam ekran", 36, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 90, -486, 260, 50); var z = UI.Resim(p, "TamEkran", "UI/UI_Dugme", UI.Mor, true); z.rectTransform.Yer(1, 1, -478, -486, 52, 52); z.pixelsPerUnitMultiplier = 2.4f;
            var t = z.gameObject.AddComponent<Toggle>(); var i2 = UI.Resim(z.transform, "Isaret", "UI/UI_Daire", UI.Altin); i2.rectTransform.Dolu(12, 12, 12, 12); t.graphic = i2; t.targetGraphic = z; var n = t.navigation; n.mode = Navigation.Mode.None; t.navigation = n;
            var b = UI.Dugme(p, "Kapat", "Tamam"); ((RectTransform)b.transform).Yer(.5f, 0, 0, 44, 260, 72); UI.Bagla(s, "master", k[0], "music", k[1], "effects", k[2], "textSpeed", k[3], "fullscreen", t, "close", b); kok.SetActive(false); return s;
        }
        static ConfirmDialog Onay(Transform ust)
        {
            var p = UI.Pencere(ust, "OnayPenceresi", null, 820, 360, out var kok); var c = kok.AddComponent<ConfirmDialog>(); var m = UI.Metin(p, "Mesaj", "", 40, UI.Yazi); m.rectTransform.Yer(.5f, 1, 0, -50, 700, 150);
            var e = UI.Dugme(p, "Evet", "Evet"); ((RectTransform)e.transform).Yer(.5f, 0, 160, 50, 280, 76); var h = UI.Dugme(p, "Vazgec", "Vazgeç"); ((RectTransform)h.transform).Yer(.5f, 0, -160, 50, 280, 76);
            UI.Bagla(c, "message", m, "yesLabel", e.GetComponentInChildren<TMP_Text>(), "yes", e, "no", h); kok.SetActive(false); return c;
        }

        // ------------------------------------------------------------------ ana menü
        static void AnaMenu()
        {
            YeniSahne(); var t = UI.Tuval("MenuCanvas", 0).transform; TamEkran(t, "Arka", "Backgrounds/BG_IkinciEvren"); Golge(t, "Golge", Vector2.zero, new Vector2(.6f, 1), .96f, true);
            UI.Metin(t, "Baslik", "Nora", 210, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, .5f, 150, 270, 800, 240); UI.Resim(t, "Cizgi", null, UI.A(UI.Altin, .8f)).rectTransform.Yer(0, .5f, 158, 140, 400, 2);
            var b = new Button[4]; string[] ad = { "Oyuna Başla", "Devam Et", "Ayarlar", "Çıkış" }; for (int i = 0; i < 4; i++) { b[i] = UI.Dugme(t, "Dugme_" + i, ad[i], 42); ((RectTransform)b[i].transform).Yer(0, .5f, 150, 60 - i * 104, 420, 86); }
            var m = new GameObject("AnaMenu").AddComponent<MainMenu>(); UI.Bagla(m, "start", b[0], "resume", b[1], "settings", b[2], "quit", b[3], "settingsPanel", Ayarlar(t), "confirm", Onay(t)); Kaydet(VNYol.Menu);
        }
        // ------------------------------------------------------------------ yükleme ekranı
        static void Yukleme()
        {
            YeniSahne(); var t = UI.Tuval("YuklemeCanvas", 0).transform; TamEkran(t, "Arka", "Backgrounds/BG_DilekAgaci"); Golge(t, "Golge", Vector2.zero, new Vector2(1, .55f), .98f);
            UI.Metin(t, "Yazi", "Yükleniyor", 44, UI.Soluk).rectTransform.Yer(.5f, 0, 0, 210, 600, 60); var y = UI.Metin(t, "Yuzde", "%0", 64, UI.Yazi); y.rectTransform.Yer(.5f, 0, 0, 132, 400, 80);
            var z = UI.Resim(t, "CubukZemin", null, UI.A(UI.Mor, .9f)); z.rectTransform.Yer(.5f, 0, 0, 106, 1100, 10); var d = UI.Resim(z.transform, "Cubuk", "UI/UI_Beyaz", UI.Altin); d.rectTransform.Dolu(); d.type = Image.Type.Filled; d.fillMethod = Image.FillMethod.Horizontal; d.fillAmount = 0;
            UI.Bagla(new GameObject("Yukleme").AddComponent<LoadingScreen>(), "bar", d, "percent", y); Kaydet(VNYol.Yukleme);
        }
        // ------------------------------------------------------------------ oyun
        static T Yonetici<T>(Transform ust) where T : Component { var g = new GameObject(typeof(T).Name); g.transform.SetParent(ust); return g.AddComponent<T>(); }
        static void Oyun()
        {
            var kam = YeniSahne(); var tuval = UI.Tuval("OyunCanvas", 0); var t = tuval.transform; var yon = new GameObject("Yonetim").transform;
            var bgm = Yonetici<BackgroundManager>(yon); var chm = Yonetici<CharacterManager>(yon); var dlm = Yonetici<DialogueManager>(yon); var scm = Yonetici<ChoiceManager>(yon); var mgm = Yonetici<MinigameManager>(yon); var cut = Yonetici<CutscenePlayer>(yon); var stm = Yonetici<StoryManager>(yon); var uim = Yonetici<UIManager>(yon);

            // arka plan
            var cerceve = UI.Kutu(t, "ArkaPlan").Dolu(); var geri = TamEkran(cerceve, "Onceki", null); geri.color = Color.black; var on = TamEkran(cerceve, "Simdiki", null); on.color = new Color(1, 1, 1, 0); UI.Bagla(bgm, "back", geri, "front", on, "frame", cerceve);

            // hikâye katmanı (büyüteç modunda tamamı gizlenir)
            var hik = UI.Kutu(t, "HikayeKatmani").Dolu(); var hikG = hik.gameObject.AddComponent<CanvasGroup>(); var kar = UI.Kutu(hik, "Karakterler").Dolu(); UI.Bagla(chm, "layer", kar);
            var kart = UI.Kutu(hik, "Kart").Yer(.5f, .5f, 0, 130, 700, 480); var kc = UI.Resim(kart, "Cerceve", "UI/UI_Panel", Color.white); kc.rectTransform.Dolu(); var ki = UI.Resim(kart, "Gorsel", null, Color.white); ki.rectTransform.Dolu(18, 18, 18, 18); ki.preserveAspect = true;
            var tik = UI.Resim(hik, "TiklamaAlani", null, Color.clear, true); tik.rectTransform.Dolu(); var ca = tik.gameObject.AddComponent<ClickArea>();

            var kutu = UI.Resim(hik, "DiyalogKutusu", "UI/UI_Panel", new Color(1, 1, 1, .86f)); var kr = kutu.rectTransform; kr.anchorMin = new Vector2(.5f, 0); kr.anchorMax = new Vector2(.5f, 0); kr.pivot = new Vector2(.5f, 0); kr.anchoredPosition = new Vector2(0, 30); kr.sizeDelta = new Vector2(1600, 218); var kg = kutu.gameObject.AddComponent<CanvasGroup>(); kg.blocksRaycasts = false;
            var govde = UI.Metin(kr, "Metin", "", 38, UI.Yazi, TextAlignmentOptions.TopLeft); govde.rectTransform.Dolu(270, 28, 100, 40); govde.lineSpacing = 4;
            var isim = UI.Resim(kr, "Isim", "UI/UI_Panel", Color.white); isim.rectTransform.Yer(0, 1, 250, 34, 330, 66); var isimY = UI.Metin(isim.transform, "Yazi", "", 38, UI.Altin); isimY.rectTransform.Dolu(12, 2, 12, 0);
            var por = UI.Resim(kr, "Portre", "UI/UI_Daire", new Color(.28f, .2f, .4f)); por.rectTransform.Yer(0, 0, 26, 16, 206, 206); var mask = por.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true; var pi = UI.Resim(por.transform, "Yuz", null, Color.white); pi.rectTransform.Dolu(8, 0, 8, 6); pi.preserveAspect = true; UI.Resim(por.transform, "Cizgi", "UI/UI_DaireCizgi", UI.Altin).rectTransform.Dolu();
            var ok = UI.Resim(kr, "Ok", "UI/UI_Ok", UI.Altin); ok.rectTransform.Yer(1, 0, -38, 34, 40, 40);
            UI.Bagla(dlm, "box", kg, "body", govde, "nameText", isimY, "namePlate", isim.gameObject, "portraitFrame", por.gameObject, "portrait", pi, "arrow", ok, "clickArea", ca, "bodyRect", govde.rectTransform, "cardRoot", kart.gameObject, "card", ki);
            var buyutec = UI.Simge(hik, "Buyutec", "UI/UI_Buyutec", 84); ((RectTransform)buyutec.transform).Yer(1, 0, -44, 262, 84, 84);

            // seçenekler
            var sec = UI.Resim(hik, "Secenekler", null, new Color(.06f, .04f, .1f, .62f), true); sec.rectTransform.Dolu(); var liste = UI.Kutu(sec.transform, "Liste").Yer(.5f, .5f, 0, 20, 900, 600); var vl = liste.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 20; vl.childAlignment = TextAnchor.MiddleCenter; vl.childControlHeight = vl.childControlWidth = true; vl.childForceExpandHeight = false;
            var soru = UI.Metin(liste, "Soru", "", 44, UI.Yazi); soru.gameObject.AddComponent<LayoutElement>().preferredHeight = 70; var sab = UI.Dugme(liste, "SecenekSablonu", "Seçenek", 38); sab.image.color = UI.A(UI.Koyu, .9f); sab.gameObject.AddComponent<LayoutElement>().preferredHeight = 92; UI.Bagla(scm, "root", sec.gameObject, "prompt", soru, "template", sab);
            var mini = UI.Kutu(hik, "MiniOyunlar").Dolu(); UI.Bagla(mgm, "layer", mini);

            // üst menü
            var ust = UI.Kutu(t, "UstMenu").Dolu(); var ustG = ust.gameObject.AddComponent<CanvasGroup>(); var bas = UI.Resim(ust, "DugumAdi", "UI/UI_Dugme", UI.A(UI.Koyu, .6f)); bas.rectTransform.Yer(0, 1, 36, -30, 380, 56); var basY = UI.Metin(bas.transform, "Yazi", "", 30, UI.Soluk); basY.rectTransform.Dolu(16, 0, 16, 0);
            var tut = UI.Resim(ust, "MenuDisi", null, Color.clear, true); tut.rectTransform.Dolu(); var tutB = tut.gameObject.AddComponent<Button>(); tutB.transition = Selectable.Transition.None; tut.gameObject.SetActive(false);
            var mb = UI.Simge(ust, "MenuDugmesi", "UI/UI_Menu", 72); ((RectTransform)mb.transform).Yer(1, 1, -36, -24, 72, 72); var ml = UI.Resim(ust, "MenuListesi", "UI/UI_Panel", A97(), true); ml.rectTransform.Yer(1, 1, -36, -108, 430, 446);
            string[] mad = { "Karakter Profili", "Özellikler ve Puanlar", "Ayarlar", "Ana Menüye Dön", "Oyundan Çık" }; var md = new Button[5]; for (int i = 0; i < 5; i++) { md[i] = UI.Dugme(ml.transform, "Secenek_" + i, mad[i], 34, false); ((RectTransform)md[i].transform).Yer(.5f, 1, 0, -22 - i * 81, 384, 72); } ml.gameObject.SetActive(false);

            // büyüteç modu
            var inc = UI.Resim(t, "Inceleme", null, Color.clear, true); inc.rectTransform.Dolu(); UI.Bagla(inc.gameObject.AddComponent<InspectView>(), "backgrounds", bgm, "canvas", tuval); var don = UI.Dugme(inc.transform, "GeriDon", "Geri dön"); ((RectTransform)don.transform).Yer(0, 1, 36, -30, 240, 72);
            var ipk = UI.Resim(inc.transform, "Ipucu", "UI/UI_Dugme", UI.A(UI.Koyu, .55f)); ipk.rectTransform.Yer(.5f, 0, 0, 26, 760, 52); UI.Metin(ipk.transform, "Yazi", "Tekerlekle yakınlaş, sürükleyerek gez", 28, UI.Soluk).rectTransform.Dolu(); inc.gameObject.SetActive(false);

            // bildirim
            var bil = UI.Resim(t, "Bildirim", "UI/UI_Panel", A97()); bil.rectTransform.Yer(1, 1, -36, -112, 330, 84); var bilG = bil.gameObject.AddComponent<CanvasGroup>(); bilG.alpha = 0; bilG.blocksRaycasts = false; var bilY = UI.Metin(bil.transform, "Yazi", "", 34, UI.Altin); bilY.rectTransform.Dolu(16, 6, 16, 6); bilY.enableAutoSizing = true; bilY.fontSizeMin = 18; bilY.fontSizeMax = 34;

            // paneller
            var prof = Profil(t, out var profK); var puan = Puanlar(t, out var puanK); var ayar = Ayarlar(t);
            var sonP = UI.Pencere(t, "BolumSonu", "Bölüm 1 bitti", 800, 360, out var son); UI.Metin(sonP, "Mesaj", "[Yer tutucu] Bölüm sonu metni", 36, UI.Yazi).rectTransform.Yer(.5f, 1, 0, -136, 680, 80); var sonB = UI.Dugme(sonP, "AnaMenu", "Ana menüye dön"); ((RectTransform)sonB.transform).Yer(.5f, 0, 0, 44, 360, 76); son.SetActive(false); var onay = Onay(t);

            // en üst: hazır sahne düğmesi ve karartma
            var t2 = UI.Tuval("GecisCanvas", 100).transform; var vk = UI.Resim(t2, "AniVideosu", null, Color.black, true); vk.rectTransform.Dolu(); var vr = UI.Kutu(vk.transform, "Goruntu"); vr.Dolu(); var vi = vr.gameObject.AddComponent<RawImage>(); vi.raycastTarget = false; var vf = vr.gameObject.AddComponent<AspectRatioFitter>(); vf.aspectMode = AspectRatioFitter.AspectMode.FitInParent; vf.aspectRatio = 16f / 9;
            var vs = cut.gameObject.AddComponent<AudioSource>(); vs.playOnAwake = false; var vp = cut.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>(); vp.playOnAwake = false; vp.isLooping = false; vp.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture; vp.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource; vp.waitForFirstFrame = true; vp.skipOnDrop = true; vp.controlledAudioTrackCount = 1; vp.EnableAudioTrack(0, true);
            var dev = UI.Dugme(t2, "Devam", "Devam"); ((RectTransform)dev.transform).Yer(1, 0, -50, 44, 250, 72); var fad = UI.Resim(t2, "Karartma", null, Color.black, true); fad.rectTransform.Dolu(); var fg = fad.gameObject.AddComponent<CanvasGroup>(); fg.alpha = 0; fg.blocksRaycasts = false; var sf = fad.gameObject.AddComponent<ScreenFader>();

            UI.Bagla(cut, "gameCanvas", tuval, "gameCamera", kam, "fader", sf, "continueButton", dev, "videoLayer", vk.gameObject, "videoImage", vi, "video", vp, "videoSound", vs);
            UI.Bagla(stm, "backgrounds", bgm, "characters", chm, "dialogue", dlm, "choices", scm, "minigames", mgm, "cutscenes", cut, "fader", sf);
            UI.Bagla(uim, "dialogue", dlm, "backgrounds", bgm, "story", stm, "menuButton", mb, "menuCatcher", tutB, "menuList", ml.gameObject, "profileButton", md[0], "statsButton", md[1], "settingsButton", md[2], "mainMenuButton", md[3], "quitButton", md[4],
                "profilePanel", prof, "statsPanel", puan, "profileClose", profK, "statsClose", puanK, "settingsPanel", ayar, "confirm", onay, "inspectButton", buyutec, "inspectBack", don, "inspectRoot", inc.gameObject, "hiddenWhileInspecting", new Object[] { hikG, ustG },
                "nodeTitle", basY, "toast", bilY, "toastGroup", bilG, "endPanel", son, "endMenuButton", sonB);
            VNInceleme.Kur(); Kaydet(VNYol.Oyun);
        }
        static Color A97() => Color.white;

        static GameObject Profil(Transform ust, out Button kapat)
        {
            var p = UI.Pencere(ust, "ProfilPaneli", "Karakter Profili", 1440, 900, out var kok); var c = kok.AddComponent<ProfilePanel>(); var sol = UI.Kutu(p, "Sekmeler").Yer(0, 1, 60, -136, 300, 680); var v = sol.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 12; v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false;
            var s = UI.Dugme(sol, "SekmeSablonu", "Karakter", 32, false); s.gameObject.AddComponent<LayoutElement>().preferredHeight = 72; var f = UI.Resim(p, "Figur", null, Color.white); f.rectTransform.Yer(0, 0, 400, 50, 460, 730); f.preserveAspect = true;
            var ad = UI.Metin(p, "Ad", "", 64, UI.Altin, TextAlignmentOptions.Left); ad.rectTransform.Yer(0, 1, 900, -140, 480, 84); var ac = UI.Metin(p, "Aciklama", "", 34, UI.Yazi, TextAlignmentOptions.TopLeft); ac.rectTransform.Yer(0, 1, 900, -236, 480, 220); var oz = UI.Metin(p, "Ozellikler", "", 34, UI.Soluk, TextAlignmentOptions.TopLeft); oz.rectTransform.Yer(0, 1, 900, -470, 480, 240);
            kapat = UI.Dugme(p, "Kapat", "Kapat"); ((RectTransform)kapat.transform).Yer(1, 0, -60, 44, 240, 72); UI.Bagla(c, "tabTemplate", s, "title", ad, "description", ac, "traits", oz, "figure", f); kok.SetActive(false); return kok;
        }
        static GameObject Puanlar(Transform ust, out Button kapat)
        {
            var p = UI.Pencere(ust, "PuanPaneli", "Özellikler ve Puanlar", 1100, 820, out var kok); var c = kok.AddComponent<StatsPanel>(); var l = UI.Kutu(p, "Liste").Yer(.5f, 1, 0, -136, 940, 520); var v = l.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 18; v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false;
            var r = UI.Kutu(l, "SatirSablonu"); r.gameObject.AddComponent<LayoutElement>().preferredHeight = 130; UI.Metin(r, "Ad", "Özellik", 40, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 0, 0, 700, 50); UI.Metin(r, "Puan", "0", 46, UI.Altin, TextAlignmentOptions.Right).rectTransform.Yer(1, 1, 0, 0, 200, 50); UI.Metin(r, "Aciklama", "", 28, UI.Soluk, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 0, -50, 900, 40);
            var z = UI.Resim(r, "Cubuk", null, UI.A(UI.Mor, .9f)); z.rectTransform.Yer(0, 1, 0, -98, 940, 12); var d = UI.Resim(z.transform, "Dolu", "UI/UI_Beyaz", UI.Altin); d.rectTransform.Dolu(); d.type = Image.Type.Filled; d.fillMethod = Image.FillMethod.Horizontal;
            var t = UI.Metin(p, "Toplam", "", 38, UI.Altin, TextAlignmentOptions.Left); t.rectTransform.Yer(0, 0, 80, 48, 500, 60); kapat = UI.Dugme(p, "Kapat", "Kapat"); ((RectTransform)kapat.transform).Yer(1, 0, -60, 44, 240, 72); UI.Bagla(c, "rowTemplate", r.gameObject, "total", t); kok.SetActive(false); return kok;
        }
    }
}
