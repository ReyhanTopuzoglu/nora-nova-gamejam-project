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
        public static SettingsPanel Ayarlar(Transform ust, ProfilePanel kartlar)
        {
            var p = UI.Pencere(ust, "AyarlarPaneli", "Ayarlar", 900, 880, out var kok); var s = kok.AddComponent<SettingsPanel>(); var k = new Slider[4]; string[] ad = { "Ana ses", "Müzik", "Efektler", "Yazı hızı" };
            for (int i = 0; i < 4; i++) { UI.Metin(p, "Ad_" + i, ad[i], 36, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 90, -150 - i * 84, 260, 50); k[i] = UI.Kaydirici(p, "Kaydirici_" + i, i == 3 ? 15 : 0, i == 3 ? 100 : 1); ((RectTransform)k[i].transform).Yer(1, 1, -90, -158 - i * 84, 440, 36); }
            UI.Metin(p, "Ad_Tam", "Tam ekran", 36, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 90, -486, 260, 50); var z = UI.Resim(p, "TamEkran", "UI/UI_Dugme", UI.Mor, true); z.rectTransform.Yer(1, 1, -478, -486, 52, 52); z.pixelsPerUnitMultiplier = 2.4f;
            var t = z.gameObject.AddComponent<Toggle>(); var i2 = UI.Resim(z.transform, "Isaret", "UI/UI_Daire", UI.Altin); i2.rectTransform.Dolu(12, 12, 12, 12); t.graphic = i2; t.targetGraphic = z; var n = t.navigation; n.mode = Navigation.Mode.None; t.navigation = n;
            UI.Metin(p, "Ad_Dil", "Dil / Language", 36, UI.Yazi, TextAlignmentOptions.Left).rectTransform.Yer(0, 1, 90, -570, 280, 50); var dl = UI.Kutu(p, "Diller").Yer(1, 1, -90, -562, 440, 66); var hl = dl.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 16; hl.childControlHeight = hl.childControlWidth = true;
            var ds = UI.Dugme(dl, "DilSablonu", "", 34); var kd = UI.Dugme(p, "KartlarDugmesi", "Karakter Kartları"); ((RectTransform)kd.transform).Yer(.5f, 1, 0, -660, 440, 72);
            var b = UI.Dugme(p, "Kapat", "Tamam"); ((RectTransform)b.transform).Yer(.5f, 0, 0, 44, 260, 72); UI.Bagla(s, "languageTemplate", ds, "cardsButton", kd, "cards", kartlar, "master", k[0], "music", k[1], "effects", k[2], "textSpeed", k[3], "fullscreen", t, "close", b); var so = new SerializedObject(s); so.FindProperty("selected").colorValue = UI.Altin; so.FindProperty("unselected").colorValue = UI.A(UI.Soluk, .75f); so.ApplyModifiedPropertiesWithoutUndo(); kok.SetActive(false); return s;
        }
        static ConfirmDialog Onay(Transform ust)
        {
            var p = UI.Pencere(ust, "OnayPenceresi", null, 820, 360, out var kok); var c = kok.AddComponent<ConfirmDialog>(); var m = UI.Metin(p, "Mesaj", "", 40, UI.Yazi); m.rectTransform.Yer(.5f, 1, 0, -50, 700, 150);
            var e = UI.Dugme(p, "Evet", "Evet"); ((RectTransform)e.transform).Yer(.5f, 0, 160, 50, 280, 76); var h = UI.Dugme(p, "Vazgec", "Vazgeç"); ((RectTransform)h.transform).Yer(.5f, 0, -160, 50, 280, 76);
            UI.Bagla(c, "message", m, "yesLabel", e.GetComponentInChildren<TMP_Text>(), "yes", e, "no", h); kok.SetActive(false); return c;
        }

        // ------------------------------------------------------------------ ana menü
        /// <summary>Büşra'nın giriş görseli (Tools/VNArt/anamenu.py). Düğmeler görseldeki çerçevelerin içindedir ve görselle birlikte ölçeklenir; yazıları dile göre oyun yazar.</summary>
        static Button[] GirisEkrani(Transform t)
        {
            var arka = TamEkran(t, "Arka", "Backgrounds/BG_AnaMenu"); arka.transform.SetAsFirstSibling(); var b = new Button[4]; string[] ad = { "Yeni Oyun", "Devam Et", "Ayarlar", "Çıkış" }; float[] y = { 445, 565, 684, 802 }; var yazi = new Color(.99f, .85f, .76f);
            for (int i = 0; i < 4; i++)
            {
                var c = UI.Resim(arka.transform, "Dugme_" + i, "UI/UI_MenuCerceve", Color.white, true); var r = c.rectTransform; r.anchorMin = r.anchorMax = new Vector2(425f / 1920, 1 - y[i] / 1080); r.pivot = new Vector2(.5f, .5f); r.sizeDelta = new Vector2(430, 108); r.anchoredPosition = Vector2.zero;
                b[i] = c.gameObject.AddComponent<Button>(); UI.Renkler(b[i]); var k = b[i].colors; k.normalColor = k.selectedColor = UI.A(UI.Altin, 0); k.highlightedColor = UI.A(UI.Altin, .2f); k.pressedColor = UI.A(UI.Altin, .34f); k.disabledColor = new Color(.2f, .14f, .3f, .45f); b[i].colors = k;
                UI.Metin(c.transform, "Yazi", ad[i], 42, yazi).rectTransform.Dolu(70, 0, 70, 0);
            }
            Canlandirma(t, arka.transform); return b;
        }
        /// <summary>Giriş ekranının hareketli katmanı: görselin hemen üstünde, düğmelerin altında değil ama tıklamayı geçirir. Kart parçacıklarının görsellerini kullanır.</summary>
        static void Canlandirma(Transform t, Transform arka)
        {
            var eski = t.Find("Canlandirma"); if (eski) Object.DestroyImmediate(eski.gameObject);
            var g = new GameObject("Canlandirma", typeof(RectTransform)); var r = (RectTransform)g.transform; r.SetParent(arka, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.SetSiblingIndex(0);
            var m = g.AddComponent<MenuCanlandirma>(); Sprite S(string ad) => AssetDatabase.LoadAssetAtPath<Sprite>($"{VNYol.Sanat}/Kartlar/{ad}.png");
            UI.Bagla(m, "baloncuk", S("Kart_Baloncuk"), "yaprak", S("Kart_Tac"), "pirilti", S("Kart_Pirilti"), "zerre", S("Kart_Isik"), "pus", S("Kart_Pus"));
        }
        /// <summary>Yalnızca giriş ekranının hareketli katmanını kurar (menünün geri kalanına dokunmaz).</summary>
        public static void RunGirisCanlandirma()
        {
            AssetDatabase.Refresh(); EditorSceneManager.OpenScene(VNYol.Menu); Transform t = null; foreach (var g in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "MenuCanvas") t = g.transform;
            var arka = t.Find("Arka"); var e = arka.Find("Canlandirma"); if (e) Object.DestroyImmediate(e.gameObject); Canlandirma(arka, arka); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); Kaydet(VNYol.Menu); Debug.Log("[NoraVN] giriş ekranı canlandırması kuruldu"); EditorApplication.Exit(0);
        }
        /// <summary>Var olan ana menü sahnesinde yalnızca arka planı, başlığı ve düğmeleri yeni giriş görseliyle değiştirir.</summary>
        public static void GirisEkraniKur()
        {
            EditorSceneManager.OpenScene(VNYol.Menu); Transform t = null; foreach (var g in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "MenuCanvas") t = g.transform;
            foreach (var ad in new[] { "Arka", "Golge", "Baslik", "Cizgi", "Dugme_0", "Dugme_1", "Dugme_2", "Dugme_3" }) { var e = t.Find(ad); if (e) Object.DestroyImmediate(e.gameObject); }
            var b = GirisEkrani(t); UI.Bagla(Object.FindFirstObjectByType<MainMenu>(), "start", b[0], "resume", b[1], "settings", b[2], "quit", b[3]); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); Kaydet(VNYol.Menu); EditorApplication.Exit(0);
        }
        static void AnaMenu()
        {
            YeniSahne(); var t = UI.Tuval("MenuCanvas", 0).transform; var b = GirisEkrani(t);
            var m = new GameObject("AnaMenu").AddComponent<MainMenu>(); UI.Bagla(m, "start", b[0], "resume", b[1], "settings", b[2], "quit", b[3], "confirm", Onay(t)); MenuPanelleri(t, m); Kaydet(VNYol.Menu);
        }
        /// <summary>Uzun bölüm adları tek satırda kalsın diye yazı gerekirse biraz küçülür.</summary>
        static void DugumYazisi(TMP_Text t) { t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = 30; t.fontSizeMin = 22; }
        /// <summary>Ayarlar ve karakter kartları (ana menü). Kartlar ayarların üstünde durur.</summary>
        static void MenuPanelleri(Transform t, MainMenu m) { var k = Kartlar(t); var a = Ayarlar(t, k); k.transform.SetAsLastSibling(); UI.Bagla(m, "settingsPanel", a, "cards", k); }
        /// <summary>Var olan ana menü ve oyun sahnelerinde yalnızca Ayarlar ile Karakter Kartları panellerini yeniler; sahnelerin geri kalanına dokunmaz.</summary>
        public static void KartVeDilKur()
        {
            Transform Bul(string ad) { foreach (var g in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == ad) return g.transform; throw new System.Exception(ad + " yok"); } void Sil(Transform t, string ad) { var e = t.Find(ad); if (e) Object.DestroyImmediate(e.gameObject); }
            EditorSceneManager.OpenScene(VNYol.Menu); var mt = Bul("MenuCanvas"); Sil(mt, "AyarlarPaneli"); Sil(mt, "KartPaneli"); MenuPanelleri(mt, Object.FindFirstObjectByType<MainMenu>()); mt.Find("OnayPenceresi").SetAsLastSibling(); Kaydet(VNYol.Menu);
            EditorSceneManager.OpenScene(VNYol.Oyun); var t2 = Bul("OyunCanvas"); Sil(t2, "AyarlarPaneli"); Sil(t2, "ProfilPaneli"); Sil(t2, "KartPaneli"); var kart = Kartlar(t2); var ayar = Ayarlar(t2, kart); kart.transform.SetAsLastSibling(); t2.Find("BolumSonu").SetAsLastSibling(); t2.Find("OnayPenceresi").SetAsLastSibling();
            UI.Bagla(Object.FindFirstObjectByType<UIManager>(), "profilePanel", kart.gameObject, "settingsPanel", ayar); t2.Find("UstMenu/MenuListesi/Secenek_0/Yazi").GetComponent<TMP_Text>().text = "Karakter Kartları"; DugumYazisi(t2.Find("UstMenu/DugumAdi/Yazi").GetComponent<TMP_Text>()); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); Kaydet(VNYol.Oyun);
        }
        // ------------------------------------------------------------------ yükleme ekranı
        /// <summary>Yalnızca yükleme sahnesini yeniden kurar; öteki sahnelere dokunmaz.</summary>
        public static void RunYukleme() { AssetDatabase.Refresh(); var k = (TextureImporter)AssetImporter.GetAtPath(VNYol.Sanat + "/UI/UI_Kosu.png"); k.maxTextureSize = 4096; k.SaveAndReimport(); Yukleme(); EditorApplication.Exit(0); }
        static void Yukleme()
        {
            // Büşra'nın görseli (2026-12-20): Tools/VNArt/yukleme_katman.py ve yukleme_kosu.py
            YeniSahne(); var t = UI.Tuval("YuklemeCanvas", 0).transform; TamEkran(t, "Arka", "Backgrounds/BG_Yukleme"); Color krem = new Color32(243, 198, 139, 255), lacivert = new Color32(50, 51, 73, 255);
            RectTransform Koy(RectTransform r, float x, float ust, float w, float h, Vector2 pivot) { r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = pivot; r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x - 960, 540 - ust); return r; }   // 1920x1080 görsel konumu
            var ibre = UI.Resim(t, "Ibre", "UI/UI_Yukleme_Ibre", Color.white); Koy(ibre.rectTransform, 411.4f, 413.8f, 149, 217, new Vector2(50.4f / 149, 1 - 170.8f / 217));
            var cubuk = Koy(UI.Kutu(t, "Cubuk"), 188, 538, 1568, 54, new Vector2(0, 1)); void Kenar(string ad, Vector2 a, Vector2 b, Vector2 boy) { var r = UI.Resim(cubuk, ad, "UI/UI_Beyaz", krem).rectTransform; r.anchorMin = a; r.anchorMax = b; r.pivot = (a + b) / 2; r.sizeDelta = boy; r.anchoredPosition = Vector2.zero; }
            Kenar("Ust", new Vector2(0, 1), Vector2.one, new Vector2(0, 5)); Kenar("Alt", Vector2.zero, new Vector2(1, 0), new Vector2(0, 5)); Kenar("Sol", Vector2.zero, new Vector2(0, 1), new Vector2(5, 0)); Kenar("Sag", new Vector2(1, 0), Vector2.one, new Vector2(5, 0));
            var d = UI.Resim(cubuk, "Dolgu", "UI/UI_Beyaz", krem); d.rectTransform.Dolu(); d.type = Image.Type.Filled; d.fillMethod = Image.FillMethod.Horizontal; d.fillAmount = 0;
            var dolu = UI.Kutu(cubuk, "PariltiAlani"); dolu.Dolu(); dolu.gameObject.AddComponent<RectMask2D>(); var par = UI.Resim(dolu, "Parilti", "UI/UI_Beyaz", new Color(1, .95f, .85f, .55f)).rectTransform; par.anchorMin = par.anchorMax = new Vector2(0, .5f); par.sizeDelta = new Vector2(70, 130); par.localEulerAngles = new Vector3(0, 0, -24);
            var toz = UI.Kutu(cubuk, "Toz"); toz.Dolu(); Image Parca(string ad, float w, float h) { var i2 = UI.Resim(toz, ad, "UI/UI_Yukleme_" + ad, Color.white); i2.rectTransform.anchorMin = i2.rectTransform.anchorMax = new Vector2(0, 1); i2.rectTransform.sizeDelta = new Vector2(w, h); return i2; } var tz = Parca("Toz", 52, 47); var yl = Parca("Yildiz", 26, 24);
            var kos = UI.Kutu(cubuk, "Cocuk").gameObject.AddComponent<RawImage>(); kos.texture = UI.Sp("UI/UI_Kosu").texture; kos.raycastTarget = false; kos.uvRect = new Rect(0, .5f, 1 / 6f, .5f); var kr = kos.rectTransform; kr.anchorMin = kr.anchorMax = new Vector2(0, 1); kr.pivot = new Vector2(.5f, 28f / 585); kr.sizeDelta = new Vector2(274, 320.6f); kr.anchoredPosition = new Vector2(-124, 3);
            var yz = UI.Metin(t, "Yazi", "Yükleniyor", 50, lacivert); Koy(yz.rectTransform, 960, 628, 700, 70, new Vector2(.5f, 1)); var y = UI.Metin(t, "Yuzde", "%0", 40, lacivert); Koy(y.rectTransform, 960, 700, 400, 56, new Vector2(.5f, 1));
            var yk = new GameObject("Yukleme").AddComponent<LoadingScreen>(); UI.Bagla(yk, "bar", d, "percent", y, "fill", dolu, "shimmer", par, "hand", ibre.rectTransform, "runner", kos, "label", yz, "dustRoot", toz, "dust", tz, "star", yl); var so = new SerializedObject(yk); so.FindProperty("maxSpeed").floatValue = .28f; so.FindProperty("runCyclesPerSecond").floatValue = 1.35f;
            void Sesler(string alan, params string[] yollar) { var l = so.FindProperty(alan); l.arraySize = yollar.Length; for (int i = 0; i < yollar.Length; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(yollar[i]); }
            Sesler("stepClips", "Assets/Mezarlik/Audio/Adim_Cim_01.wav", "Assets/Mezarlik/Audio/Adim_Cim_02.wav", "Assets/Mezarlik/Audio/Adim_Cim_03.wav", "Assets/Mezarlik/Audio/Adim_Cim_04.wav", "Assets/Mezarlik/Audio/Adim_Cim_05.wav");
            Sesler("bubbleClips", "Assets/DilekAgaci/Audio/Kopuk_Patlama_1.wav", "Assets/DilekAgaci/Audio/Kopuk_Patlama_2.wav", "Assets/DilekAgaci/Audio/Kopuk_Patlama_3.wav", "Assets/DilekAgaci/Audio/Kopuk_Patlama_4.wav");
            so.ApplyModifiedPropertiesWithoutUndo(); Kaydet(VNYol.Yukleme);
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
            var ust = UI.Kutu(t, "UstMenu").Dolu(); var ustG = ust.gameObject.AddComponent<CanvasGroup>(); var bas = UI.Resim(ust, "DugumAdi", "UI/UI_Dugme", UI.A(UI.Koyu, .6f)); bas.rectTransform.Yer(0, 1, 36, -30, 380, 56); var basY = UI.Metin(bas.transform, "Yazi", "", 30, UI.Soluk); basY.rectTransform.Dolu(16, 0, 16, 0); DugumYazisi(basY);
            var tut = UI.Resim(ust, "MenuDisi", null, Color.clear, true); tut.rectTransform.Dolu(); var tutB = tut.gameObject.AddComponent<Button>(); tutB.transition = Selectable.Transition.None; tut.gameObject.SetActive(false);
            var mb = UI.Simge(ust, "MenuDugmesi", "UI/UI_Menu", 72); ((RectTransform)mb.transform).Yer(1, 1, -36, -24, 72, 72); var ml = UI.Resim(ust, "MenuListesi", "UI/UI_Panel", A97(), true); ml.rectTransform.Yer(1, 1, -36, -108, 430, 446);
            string[] mad = { "Karakter Kartları", "Özellikler ve Puanlar", "Ayarlar", "Ana Menüye Dön", "Oyundan Çık" }; var md = new Button[5]; for (int i = 0; i < 5; i++) { md[i] = UI.Dugme(ml.transform, "Secenek_" + i, mad[i], 34, false); ((RectTransform)md[i].transform).Yer(.5f, 1, 0, -22 - i * 81, 384, 72); } ml.gameObject.SetActive(false);

            // büyüteç modu
            var inc = UI.Resim(t, "Inceleme", null, Color.clear, true); inc.rectTransform.Dolu(); UI.Bagla(inc.gameObject.AddComponent<InspectView>(), "backgrounds", bgm, "canvas", tuval); var don = UI.Dugme(inc.transform, "GeriDon", "Geri dön"); ((RectTransform)don.transform).Yer(0, 1, 36, -30, 240, 72);
            var ipk = UI.Resim(inc.transform, "Ipucu", "UI/UI_Dugme", UI.A(UI.Koyu, .55f)); ipk.rectTransform.Yer(.5f, 0, 0, 26, 760, 52); UI.Metin(ipk.transform, "Yazi", "Tekerlekle yakınlaş, sürükleyerek gez", 28, UI.Soluk).rectTransform.Dolu(); inc.gameObject.SetActive(false);

            // bildirim
            var bil = UI.Resim(t, "Bildirim", "UI/UI_Panel", A97()); bil.rectTransform.Yer(1, 1, -36, -112, 330, 84); var bilG = bil.gameObject.AddComponent<CanvasGroup>(); bilG.alpha = 0; bilG.blocksRaycasts = false; var bilY = UI.Metin(bil.transform, "Yazi", "", 34, UI.Altin); bilY.rectTransform.Dolu(16, 6, 16, 6); bilY.enableAutoSizing = true; bilY.fontSizeMin = 18; bilY.fontSizeMax = 34;

            // paneller
            var puan = Puanlar(t, out var puanK); var prof = Kartlar(t); var ayar = Ayarlar(t, prof); prof.transform.SetAsLastSibling();
            var sonP = UI.Pencere(t, "BolumSonu", "Bölüm 1 bitti", 800, 360, out var son); UI.Metin(sonP, "Mesaj", "[Yer tutucu] Bölüm sonu metni", 36, UI.Yazi).rectTransform.Yer(.5f, 1, 0, -136, 680, 80); var sonB = UI.Dugme(sonP, "AnaMenu", "Ana menüye dön"); ((RectTransform)sonB.transform).Yer(.5f, 0, 0, 44, 360, 76); son.SetActive(false); var onay = Onay(t);

            // en üst: hazır sahne düğmesi ve karartma
            var t2 = UI.Tuval("GecisCanvas", 100).transform; var vk = UI.Resim(t2, "AniVideosu", null, Color.black, true); vk.rectTransform.Dolu(); var vr = UI.Kutu(vk.transform, "Goruntu"); vr.Dolu(); var vi = vr.gameObject.AddComponent<RawImage>(); vi.raycastTarget = false; var vf = vr.gameObject.AddComponent<AspectRatioFitter>(); vf.aspectMode = AspectRatioFitter.AspectMode.FitInParent; vf.aspectRatio = 16f / 9;
            var vs = cut.gameObject.AddComponent<AudioSource>(); vs.playOnAwake = false; var vp = cut.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>(); vp.playOnAwake = false; vp.isLooping = false; vp.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture; vp.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource; vp.waitForFirstFrame = true; vp.skipOnDrop = true; vp.controlledAudioTrackCount = 1; vp.EnableAudioTrack(0, true);
            var dev = UI.Dugme(t2, "Devam", "Devam"); ((RectTransform)dev.transform).Yer(1, 0, -50, 44, 250, 72); var fad = UI.Resim(t2, "Karartma", null, Color.black, true); fad.rectTransform.Dolu(); var fg = fad.gameObject.AddComponent<CanvasGroup>(); fg.alpha = 0; fg.blocksRaycasts = false; var sf = fad.gameObject.AddComponent<ScreenFader>();

            UI.Bagla(cut, "gameCanvas", tuval, "gameCamera", kam, "fader", sf, "continueButton", dev, "videoLayer", vk.gameObject, "videoImage", vi, "video", vp, "videoSound", vs);
            UI.Bagla(stm, "backgrounds", bgm, "characters", chm, "dialogue", dlm, "choices", scm, "minigames", mgm, "cutscenes", cut, "fader", sf);
            UI.Bagla(uim, "dialogue", dlm, "backgrounds", bgm, "story", stm, "menuButton", mb, "menuCatcher", tutB, "menuList", ml.gameObject, "profileButton", md[0], "statsButton", md[1], "settingsButton", md[2], "mainMenuButton", md[3], "quitButton", md[4],
                "profilePanel", prof.gameObject, "statsPanel", puan, "statsClose", puanK, "settingsPanel", ayar, "confirm", onay, "inspectButton", buyutec, "inspectBack", don, "inspectRoot", inc.gameObject, "hiddenWhileInspecting", new Object[] { hikG, ustG },
                "nodeTitle", basY, "toast", bilY, "toastGroup", bilG, "endPanel", son, "endMenuButton", sonB);
            VNInceleme.Kur(); Kaydet(VNYol.Oyun);
        }
        static Color A97() => Color.white;

        /// <summary>Karakter kartları: 4x2 küçük kart ve üstünde büyüyerek açılan tek kart. Görseller karakter dosyalarındaki hâliyle kullanılır.</summary>
        static ProfilePanel Kartlar(Transform ust)
        {
            Color petrol = new Color(.13f, .33f, .4f), lavanta = new Color(.8f, .72f, .96f), kartRengi = new Color(.24f, .17f, .36f);
            var p = UI.Pencere(ust, "KartPaneli", "Karakter Kartları", 1560, 980, out var kok); var c = kok.AddComponent<ProfilePanel>(); var pg = p.gameObject.AddComponent<CanvasGroup>();
            var l = UI.Kutu(p, "Kartlar").Yer(.5f, 1, 0, -130, 1420, 728); var g = l.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(334, 354); g.spacing = new Vector2(28, 20); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 4;
            Image Portre(Transform u, string ad, float boy) { var d = UI.Resim(u, ad, "UI/UI_Daire", petrol); d.rectTransform.sizeDelta = new Vector2(boy, boy); d.gameObject.AddComponent<Mask>().showMaskGraphic = true; var y = UI.Resim(d.transform, "Yuz", null, Color.white); y.rectTransform.Dolu(boy * .035f, 0, boy * .035f, boy * .03f); y.preserveAspect = true; UI.Resim(d.transform, "Cizgi", "UI/UI_DaireCizgi", UI.Altin).rectTransform.Dolu(); return d; }
            TMP_Text Sigan(TMP_Text t, float enAz) { t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = enAz; return t; }

            var s = UI.Dugme(l, "KartSablonu", null, 34); s.image.color = kartRengi; var zem = UI.Resim(s.transform, "AltIsik", "UI/UI_Gecis", UI.A(petrol, .55f)); zem.rectTransform.Dolu(6, 6, 6, 150); zem.transform.SetAsFirstSibling();
            Portre(s.transform, "Portre", 208).rectTransform.Yer(.5f, 1, 0, -18, 208, 208); Sigan(UI.Metin(s.transform, "Ad", "", 40, UI.Altin), 26).rectTransform.Yer(.5f, 0, 0, 66, 300, 52); Sigan(UI.Metin(s.transform, "Unvan", "", 27, lavanta), 18).rectTransform.Yer(.5f, 0, 0, 24, 304, 42);
            var kapat = UI.Dugme(p, "Kapat", "Kapat"); ((RectTransform)kapat.transform).Yer(.5f, 0, 0, 30, 240, 72);

            var ac = UI.Resim(kok.transform, "AcikKart", null, new Color(.05f, .03f, .09f, .72f), true); ac.rectTransform.Dolu(); var ag = ac.gameObject.AddComponent<CanvasGroup>(); var dis = ac.gameObject.AddComponent<Button>(); dis.transition = Selectable.Transition.None; var nv = dis.navigation; nv.mode = Navigation.Mode.None; dis.navigation = nv;
            var k = UI.Resim(ac.transform, "Kart", "UI/UI_Panel", Color.white, true).rectTransform; k.Yer(.5f, .5f, 0, 0, 1240, 780); var sol = UI.Resim(k, "Vitrin", "UI/UI_Dugme", UI.A(petrol, .8f)); sol.rectTransform.Yer(0, .5f, 36, 0, 440, 708); sol.gameObject.AddComponent<Mask>().showMaskGraphic = true; UI.Resim(sol.transform, "Isik", "UI/UI_Gecis", UI.A(new Color(.45f, .34f, .62f), .85f)).rectTransform.Dolu();
            var f = UI.Resim(sol.transform, "Figur", null, Color.white); f.rectTransform.Dolu(14, 14, 14, 22); f.preserveAspect = true; var sah = UI.Kutu(sol.transform, "Sahne").Dolu().gameObject.AddComponent<RawImage>(); sah.raycastTarget = false; sah.enabled = false; var po = Portre(k, "BuyukPortre", 384); po.rectTransform.Yer(0, .5f, 64, 0, 384, 384);
            var cz = UI.Resim(k, "VitrinCizgi", "UI/UI_DugmeCizgi", UI.A(UI.Altin, .6f)); cz.rectTransform.Yer(0, .5f, 36, 0, 440, 708);
            var ad2 = Sigan(UI.Metin(k, "Ad", "", 76, UI.Altin, TextAlignmentOptions.Left), 44); ad2.rectTransform.Yer(0, 1, 524, -56, 660, 92); var un = Sigan(UI.Metin(k, "Unvan", "", 38, lavanta, TextAlignmentOptions.Left), 26); un.rectTransform.Yer(0, 1, 526, -148, 660, 52); UI.Resim(k, "AyracCizgi", null, UI.A(UI.Altin, .5f)).rectTransform.Yer(0, 1, 526, -214, 640, 2);
            var me = Sigan(UI.Metin(k, "Tanitim", "", 38, UI.Yazi, TextAlignmentOptions.TopLeft), 28); me.rectTransform.Yer(0, 1, 526, -240, 650, 220); me.lineSpacing = 6; var so = UI.Resim(k, "SozZemini", "UI/UI_Dugme", UI.A(kartRengi, .9f)); so.rectTransform.Yer(0, 1, 524, -478, 660, 150); UI.Resim(so.transform, "Serit", null, UI.Altin).rectTransform.Yer(0, .5f, 22, 0, 4, 96);
            var sz = Sigan(UI.Metin(so.transform, "Soz", "", 36, lavanta, TextAlignmentOptions.Left), 26); sz.rectTransform.Dolu(46, 10, 24, 10); var kk = UI.Dugme(k, "Kapat", "Kapat"); ((RectTransform)kk.transform).Yer(1, 0, -56, 44, 240, 72);
            UI.Bagla(c, "cardTemplate", s, "close", kapat, "window", pg, "detail", ag, "detailCard", k, "detailClose", kk, "detailCatcher", dis, "title", ad2, "subtitle", un, "description", me, "quote", sz, "figure", f, "portrait", po.transform.Find("Yuz").GetComponent<Image>(), "portraitFrame", po.gameObject, "stageImage", sah); ac.gameObject.SetActive(false); kok.SetActive(false); return c;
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
