using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN.EditorTools
{
    /// <summary>Mini oyunların prefab'larını kurar. Her biri bağımsızdır.</summary>
    public static class VNMiniOyunKurucu
    {
        static T Temel<T>(string ad, out RectTransform kok, out TMP_Text geri) where T : MinigameBase
        {
            var z = UI.Resim(null, ad, null, new Color(.1f, .07f, .16f, 1), true); kok = z.rectTransform.Dolu(); var g = z.gameObject.AddComponent<T>();
            var b = UI.Metin(kok, "Baslik", "", 60, UI.Altin); b.rectTransform.Yer(.5f, 1, 0, -28, 1200, 76); var n = UI.Metin(kok, "Nasil", "", 32, UI.Soluk); n.rectTransform.Yer(.5f, 1, 0, -106, 1400, 46);
            geri = UI.Metin(kok, "GeriBildirim", "", 34, UI.Yazi); geri.rectTransform.Yer(.5f, 0, 0, 34, 1300, 60); UI.Bagla(g, "title", b, "instructions", n, "feedback", geri); return g;
        }
        static MinigameBase Kaydet(MinigameBase g, string id)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g.gameObject, $"{VNYol.Prefab}/{g.name}.prefab").GetComponent<MinigameBase>(); Object.DestroyImmediate(g.gameObject);
            var d = VNVeri.Mini(id); d.prefab = p; EditorUtility.SetDirty(d); return p;
        }
        public static void Kur() { Puzzle(); Yol(); Yon(); Saat(); Koridor(); Kaydirma(); Yapboz(); AssetDatabase.SaveAssets(); }
        public static void RunCommandLine() { VNVeri.Kur(); Kur(); var h = VNDenetim.Hatalar(); foreach (var x in h) Debug.LogWarning("[NoraVN] " + x); VNDenetim.Denetle(); EditorApplication.Exit(h.Count == 0 ? 0 : 1); }
        static AudioClip Tik => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/PH_SFX_Tick.wav");

        static void Puzzle()
        {
            var g = Temel<MemoryPuzzleGame>("VN_MiniOyun_AniPuzzle", out var kok, out _); var alan = UI.Kutu(kok, "Alan").Yer(.5f, .5f, 0, -24, 1400, 740); var tahta = UI.Kutu(alan, "Tahta").Yer(.5f, .5f, 0, 0, 1300, 730);
            var ani = UI.Resim(kok, "AniSahnesi", null, Color.black, true); ani.rectTransform.Dolu(); var cg = ani.gameObject.AddComponent<CanvasGroup>(); var im = UI.Resim(ani.transform, "Gorsel", null, Color.white); im.rectTransform.Dolu(); im.preserveAspect = true;
            var alt = UI.Resim(ani.transform, "Golge", "UI/UI_Gecis", UI.A(UI.Koyu, .97f)); alt.rectTransform.anchorMin = Vector2.zero; alt.rectTransform.anchorMax = new Vector2(1, .42f); alt.rectTransform.offsetMin = alt.rectTransform.offsetMax = Vector2.zero;
            var m = UI.Metin(ani.transform, "Metin", "", 40, UI.Yazi); m.rectTransform.Yer(.5f, 0, 0, 130, 1400, 120); var d = UI.Dugme(ani.transform, "Devam", "Devam"); ((RectTransform)d.transform).Yer(.5f, 0, 0, 44, 260, 68);
            UI.Bagla(g, "board", tahta, "memoryRoot", cg, "memoryImage", im, "memoryCaption", m, "memoryContinue", d); Kaydet(g, "LetheAniPuzzle");
        }
        static void Yol()
        {
            var g = Temel<RouteMapGame>("VN_MiniOyun_SincabinEvi", out var kok, out _); var ar = UI.Resim(kok, "Harita", null, Color.white); ar.rectTransform.Yer(.5f, .5f, 0, -24, 1600, 720); var h = UI.Kutu(ar.transform, "Yollar").Dolu();
            var c = UI.Resim(h, "YolSablonu", null, UI.A(UI.Altin, .5f)); var b = UI.Dugme(h, "DurakSablonu", "Durak", 30); ((RectTransform)b.transform).sizeDelta = new Vector2(230, 84); b.image.color = Color.white; b.GetComponentInChildren<TMP_Text>().color = UI.Koyu;
            var f = UI.Dugme(kok, "Devam", "Devam"); ((RectTransform)f.transform).Yer(1, 0, -60, 30, 260, 68); UI.Bagla(g, "map", h, "background", ar, "stopTemplate", b, "lineTemplate", c, "finish", f); Kaydet(g, "SincabinEvi");
        }
        static void Koridor()
        {
            var g = Temel<SearchRoomGame>("VN_MiniOyun_EvKoridoru", out var kok, out var geri); var sahne = UI.Kutu(kok, "Sahne").Yer(.5f, .5f, 0, 0, 1920, 1080); sahne.SetAsFirstSibling(); var ar = UI.Resim(sahne, "Arka", null, Color.white); ar.rectTransform.Dolu();
            var ya = UI.Resim(sahne, "AnahtarYamasi", null, Color.white); var b = UI.Dugme(sahne, "NoktaSablonu", null, 0, false); b.image.color = UI.Altin; var c = b.colors; c.normalColor = c.selectedColor = new Color(1, 1, 1, 0); c.highlightedColor = new Color(1, 1, 1, .2f); c.pressedColor = new Color(1, 1, 1, .34f); b.colors = c;
            var pa = UI.Resim(sahne, "Parilti", "UI/UI_DaireCizgi", UI.Altin); pa.rectTransform.Yer(.5f, .5f, 0, 0, 190, 190);
            var go = UI.Resim(kok, "UstGolge", "UI/UI_Gecis", UI.A(UI.Koyu, .9f)); go.transform.SetSiblingIndex(1); go.rectTransform.Yer(.5f, 1, 0, 0, 1920, 210); go.rectTransform.pivot = new Vector2(.5f, .5f); go.rectTransform.anchoredPosition = new Vector2(0, -105); go.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
            var us = UI.Kutu(kok, "Ust").Dolu(); us.SetSiblingIndex(1); var ug = us.gameObject.AddComponent<CanvasGroup>(); ug.blocksRaycasts = false; go.transform.SetParent(us, false); kok.Find("Baslik").SetParent(us, false); kok.Find("Nasil").SetParent(us, false);
            var al = UI.Resim(kok, "AltPanel", "UI/UI_Panel", new Color(1, 1, 1, .9f)); al.rectTransform.Yer(.5f, 0, 0, 22, 1200, 84); al.transform.SetSiblingIndex(2); var ad = UI.Metin(kok, "NoktaAdi", "", 34, UI.Altin); ad.rectTransform.Yer(.5f, 0, 0, 108, 700, 46);
            var yuva = UI.Resim(kok, "AnahtarYuvasi", "UI/UI_Daire", UI.A(UI.Koyu, .9f)); yuva.rectTransform.Yer(0, 0, 60, 24, 130, 130); var maske = UI.Resim(yuva.transform, "Maske", "UI/UI_Daire", Color.white); maske.rectTransform.Dolu(8, 8, 8, 8); maske.gameObject.AddComponent<Mask>().showMaskGraphic = false; var si = UI.Resim(maske.transform, "Simge", null, Color.white); si.rectTransform.Dolu(); UI.Resim(yuva.transform, "Cizgi", "UI/UI_DaireCizgi", UI.Altin).rectTransform.Dolu();
            UI.Bagla(g, "scene", sahne, "background", ar, "patch", ya, "keyIcon", si, "glow", pa, "keySlot", yuva.gameObject, "spotTemplate", b, "header", ug, "spotName", ad, "clickSound", Tik); Kaydet(g, "EvKoridoru");
        }
        /// <summary>Hikâyede kullanılmıyor: kaydırma bulmacası zor bulundu, yerine yapboz geldi. Yedek olarak duruyor.</summary>
        static void Kaydirma()
        {
            var g = Temel<SlidingPuzzleGame>("VN_MiniOyun_Kaydirma", out var kok, out _); g.GetComponent<Image>().color = new Color(.15f, .1f, .09f); var ar = UI.Resim(kok, "Arka", null, new Color(.6f, .56f, .56f)); ar.rectTransform.Dolu(); ar.transform.SetAsFirstSibling();
            var ce = UI.Resim(kok, "Cerceve", "UI/UI_Panel", new Color(1, .86f, .62f)); ce.rectTransform.Yer(.5f, .5f, 0, -24, 500, 796); var ic = UI.Resim(ce.transform, "IcZemin", null, new Color(.07f, .05f, .05f)); ic.rectTransform.Dolu(22, 22, 22, 22); var ta = UI.Kutu(ce.transform, "Tahta").Yer(.5f, .5f, 0, 0, 446, 742);
            var ku = UI.Kutu(kok, "Yan").Yer(.5f, .5f, 590, -24, 380, 742); UI.Metin(ku, "KucukBaslik", "Tablonun tamamı", 32, UI.Soluk).rectTransform.Yer(.5f, 1, 0, 0, 380, 44); var kr = UI.Resim(ku, "Kucuk", null, Color.white); kr.rectTransform.Yer(.5f, 1, 0, -52, 230, 380); kr.preserveAspect = true;
            var ha = UI.Metin(ku, "Hamle", "", 36, UI.Yazi); ha.rectTransform.Yer(.5f, 1, 0, -452, 380, 48); var nu = UI.Dugme(ku, "Numaralar", "Numaraları göster", 30); ((RectTransform)nu.transform).Yer(.5f, 1, 0, -520, 320, 68); var ka = UI.Dugme(ku, "Karistir", "Yeniden karıştır", 30); ((RectTransform)ka.transform).Yer(.5f, 1, 0, -604, 320, 68);
            var f = UI.Dugme(kok, "Devam", "Devam"); ((RectTransform)f.transform).Yer(1, 0, -60, 30, 260, 68);
            UI.Bagla(g, "background", ar, "thumbnail", kr, "frame", ce.rectTransform, "board", ta, "moves", ha, "numbersLabel", nu.GetComponentInChildren<TMP_Text>(), "numbers", nu, "shuffle", ka, "finish", f, "slideSound", Tik, "font", VNFont.Al(), "badge", UI.Sp("UI/UI_Daire")); PrefabUtility.SaveAsPrefabAsset(g.gameObject, $"{VNYol.Prefab}/{g.name}.prefab"); Object.DestroyImmediate(g.gameObject);
        }
        static void Yapboz()
        {
            var g = Temel<JigsawGame>("VN_MiniOyun_TabloYapboz", out var kok, out _); g.GetComponent<Image>().color = new Color(.15f, .1f, .09f); var ar = UI.Resim(kok, "Arka", null, new Color(.6f, .56f, .56f)); ar.rectTransform.Dolu(); ar.transform.SetAsFirstSibling();
            var te = UI.Resim(kok, "Tepsi", "UI/UI_Panel", new Color(1, 1, 1, .5f)); te.rectTransform.Yer(.5f, .5f, -590, -24, 650, 796); var ce = UI.Resim(kok, "Cerceve", "UI/UI_Panel", new Color(1, .86f, .62f)); ce.rectTransform.Yer(.5f, .5f, 0, -24, 500, 796);
            var ic = UI.Resim(ce.transform, "IcZemin", null, new Color(.07f, .05f, .05f)); ic.rectTransform.Dolu(22, 22, 22, 22); var ta = UI.Kutu(ce.transform, "Tahta").Yer(.5f, .5f, 0, 0, 446, 742); var ki = UI.Resim(ta, "Kilavuz", null, Color.white); ki.rectTransform.Dolu();
            var ku = UI.Kutu(kok, "Yan").Yer(.5f, .5f, 590, -24, 380, 742); UI.Metin(ku, "KucukBaslik", "Tablonun tamamı", 32, UI.Soluk).rectTransform.Yer(.5f, 1, 0, 0, 380, 44); var kr = UI.Resim(ku, "Kucuk", null, Color.white); kr.rectTransform.Yer(.5f, 1, 0, -52, 280, 462); kr.preserveAspect = true;
            var sa = UI.Metin(ku, "Sayac", "", 38, UI.Yazi); sa.rectTransform.Yer(.5f, 1, 0, -534, 380, 50);
            var al = UI.Kutu(kok, "Parcalar").Yer(.5f, .5f, 0, -24, 1860, 840); var tp = UI.Kutu(al, "TepsiAlani").Yer(.5f, .5f, -590, 0, 610, 750); var ta2 = UI.Resim(al, "Tamami", null, Color.white); ta2.rectTransform.Yer(.5f, .5f, 0, 0, 446, 742);
            var f = UI.Dugme(kok, "Devam", "Devam"); ((RectTransform)f.transform).Yer(1, 0, -60, 30, 260, 68);
            UI.Bagla(g, "background", ar, "thumbnail", kr, "guide", ki, "complete", ta2, "frame", ce.rectTransform, "board", ta, "area", al, "tray", tp, "counter", sa, "finish", f, "snapSound", Tik); Kaydet(g, "TabloBulmacasi");
        }
        static void Yon()
        {
            var g = Temel<DirectionGame>("VN_MiniOyun_YonSecimi", out var kok, out var geri); var ar = UI.Resim(kok, "Arka", null, new Color(.6f, .55f, .66f)); ar.rectTransform.Dolu(); ar.transform.SetAsFirstSibling();
            var so = UI.Resim(kok, "Soru", "UI/UI_Panel", Color.white); so.rectTransform.Yer(.5f, 1, 0, -70, 980, 130); so.transform.SetSiblingIndex(1); kok.Find("Baslik").GetComponent<RectTransform>().Yer(.5f, 1, 0, -94, 940, 84); geri.fontSize = 38; geri.rectTransform.Yer(.5f, 0, 0, 100, 1300, 70);
            var sl = UI.Kutu(kok, "Secenekler").Yer(.5f, .5f, 0, -60, 1280, 520); var sh = sl.gameObject.AddComponent<HorizontalLayoutGroup>(); sh.spacing = 50; sh.childAlignment = TextAnchor.MiddleCenter; sh.childControlHeight = sh.childControlWidth = sh.childForceExpandWidth = sh.childForceExpandHeight = true;
            var os = UI.Dugme(sl, "SecenekSablonu", "", 42); os.GetComponentInChildren<TMP_Text>().rectTransform.Yer(.5f, 0, 0, 22, 360, 60); var og = UI.Resim(os.transform, "Gorsel", null, Color.white); og.rectTransform.Dolu(40, 100, 40, 36); og.preserveAspect = true;
            UI.Bagla(g, "background", ar, "optionTemplate", os, "clickSound", Tik); Kaydet(g, "YonSecimi");
        }
        static void Saat()
        {
            var g = Temel<ClockCodeGame>("VN_MiniOyun_YolAyrimi0859", out var kok, out _); var ar = UI.Resim(kok, "Arka", null, new Color(.36f, .32f, .42f)); ar.rectTransform.Dolu(); ar.transform.SetAsFirstSibling();
            // cep saati: projedeki mevcut parçalar, 960 px gövdeye göre oranlı
            const float k = 600f / 960f; var s = UI.Kutu(kok, "Saat").Yer(.5f, .5f, -430, -34, 600, 600);
            Image Parca(string ad, float w, float h, float py, float y) { var i = UI.Resim(s, ad, null, Color.white); i.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Clock/PH_Clock_{ad}.png"); var r = i.rectTransform; r.Yer(.5f, .5f, 0, y * k, w * k, h * k); r.pivot = new Vector2(.5f, py); return i; }
            Parca("Crown", 200, 280, 0, 395); Parca("Body", 960, 960, .5f, 0); Parca("Dial", 800, 800, .5f, 0); var ak = Parca("HourHand", 90, 310, .24193548f, 0); var ye = Parca("MinuteHand", 90, 460, .18478261f, 0); Parca("CenterCap", 70, 70, .5f, 0);
            var sag = UI.Kutu(kok, "Panel").Yer(.5f, .5f, 440, -34, 760, 740); var ek = UI.Resim(sag, "Ekran", "UI/UI_Panel", Color.white); ek.rectTransform.Yer(.5f, 1, 0, 0, 480, 120); var ya = UI.Metin(ek.transform, "Sifre", "", 70, UI.Yazi); ya.rectTransform.Dolu();
            var rakam = new Button[10]; for (int i = 0; i < 10; i++) { rakam[i] = UI.Dugme(sag, "Rakam_" + i, i.ToString(), 46); int c = i == 0 ? 1 : (i - 1) % 3, r = i == 0 ? 3 : (i - 1) / 3; ((RectTransform)rakam[i].transform).Yer(.5f, 1, (c - 1) * 164, -140 - r * 96, 152, 84); }
            var sil = UI.Dugme(sag, "Sil", "Sil", 34); ((RectTransform)sil.transform).Yer(.5f, 1, -164, -428, 152, 84); var gir = UI.Dugme(sag, "Onayla", "Onayla", 34); ((RectTransform)gir.transform).Yer(.5f, 1, 164, -428, 152, 84);
            var ip = UI.Kutu(sag, "Ipuclari").Yer(.5f, 1, 0, -540, 760, 66); var hl = ip.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 16; hl.childAlignment = TextAnchor.MiddleCenter; hl.childControlHeight = hl.childControlWidth = true; hl.childForceExpandWidth = true;
            var t = UI.Dugme(ip, "IpucuSablonu", "İpucu", 30); var it = UI.Metin(sag, "IpucuMetni", "", 30, UI.Soluk, TextAlignmentOptions.Top); it.rectTransform.Yer(.5f, 1, 0, -622, 760, 110);
            var f = UI.Dugme(kok, "Devam", "Devam"); ((RectTransform)f.transform).Yer(1, 0, -60, 30, 260, 68);
            UI.Bagla(g, "background", ar, "hourHand", ak.rectTransform, "minuteHand", ye.rectTransform, "shake", ek.rectTransform, "display", ya, "clueText", it, "clueTemplate", t, "erase", sil, "submit", gir, "finish", f, "digits", rakam, "keySound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/PH_SFX_Tick.wav"));
            Kaydet(g, "YolAyrimi0859");
        }
    }
}
