using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NoraVN.EditorTools
{
    /// <summary>Arayüz kurarken kullanılan küçük yardımcılar ve ortak renkler.</summary>
    public static class UI
    {
        public static readonly Color Koyu = new Color(.13f, .09f, .2f), Altin = new Color(.9f, .76f, .54f), Yazi = new Color(.97f, .94f, .99f), Soluk = new Color(.82f, .75f, .9f), Mor = new Color(.36f, .27f, .5f);
        public static Color A(Color c, float a) { c.a = a; return c; }
        public static Sprite Sp(string ad) => AssetDatabase.LoadAssetAtPath<Sprite>($"{VNYol.Sanat}/{ad}.png");

        public static RectTransform Kutu(Transform ust, string ad) { var g = new GameObject(ad, typeof(RectTransform)); g.layer = 5; g.transform.SetParent(ust, false); return (RectTransform)g.transform; }
        public static RectTransform Dolu(this RectTransform r, float sol = 0, float alt = 0, float sag = 0, float ust = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(sol, alt); r.offsetMax = new Vector2(-sag, -ust); return r; }
        public static RectTransform Yer(this RectTransform r, float ax, float ay, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
        public static Image Resim(Transform ust, string ad, string sprite, Color renk, bool tik = false)
        {
            var i = Kutu(ust, ad).gameObject.AddComponent<Image>(); i.sprite = sprite == null ? null : Sp(sprite); i.color = renk; i.raycastTarget = tik; if (i.sprite && i.sprite.border.sqrMagnitude > 0) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.3f; }
            return i;
        }
        public static TextMeshProUGUI Metin(Transform ust, string ad, string metin, float boy, Color renk, TextAlignmentOptions hiza = TextAlignmentOptions.Center)
        {
            var t = Kutu(ust, ad).gameObject.AddComponent<TextMeshProUGUI>(); t.font = VNFont.Al(); t.text = metin; t.fontSize = boy; t.color = renk; t.alignment = hiza; t.raycastTarget = false; return t;
        }
        public static Button Dugme(Transform ust, string ad, string metin, float boy = 34, bool cizgi = true)
        {
            var i = Resim(ust, ad, "UI/UI_Dugme", A(Mor, .82f), true); var b = i.gameObject.AddComponent<Button>(); Renkler(b);
            if (cizgi) Resim(i.transform, "Cizgi", "UI/UI_DugmeCizgi", A(Altin, .7f)).rectTransform.Dolu();
            if (metin != null) Metin(i.transform, "Yazi", metin, boy, Yazi).rectTransform.Dolu(16, 0, 16, 0);
            return b;
        }
        public static void Renkler(Button b)
        {
            var c = b.colors; c.normalColor = new Color(.88f, .88f, .88f); c.highlightedColor = Color.white; c.pressedColor = new Color(.68f, .66f, .72f); c.selectedColor = new Color(.88f, .88f, .88f); c.disabledColor = new Color(.6f, .6f, .6f, .55f); c.fadeDuration = .12f; b.colors = c;
            var n = b.navigation; n.mode = Navigation.Mode.None; b.navigation = n;
        }
        public static Button Simge(Transform ust, string ad, string simge, float boy)
        {
            var i = Resim(ust, ad, "UI/UI_Daire", A(Koyu, .78f), true); var b = i.gameObject.AddComponent<Button>(); Renkler(b); Resim(i.transform, "Cizgi", "UI/UI_DaireCizgi", A(Altin, .85f)).rectTransform.Dolu();
            Resim(i.transform, "Simge", simge, Altin).rectTransform.Dolu(boy * .2f, boy * .2f, boy * .2f, boy * .2f); return b;
        }
        /// <summary>Ekranı karartan zemin ve ortada çerçeveli pencere. Pencereyi döndürür.</summary>
        public static RectTransform Pencere(Transform ust, string ad, string baslik, float w, float h, out GameObject kok)
        {
            var z = Resim(ust, ad, null, new Color(.05f, .03f, .09f, .62f), true); z.rectTransform.Dolu(); kok = z.gameObject;
            var p = Resim(z.transform, "Pencere", "UI/UI_Panel", Color.white, true); p.rectTransform.Yer(.5f, .5f, 0, 0, w, h);
            if (baslik != null) { Metin(p.transform, "Baslik", baslik, 52, Altin).rectTransform.Yer(.5f, 1, 0, -30, w - 200, 70); Resim(p.transform, "AltCizgi", null, A(Altin, .45f)).rectTransform.Yer(.5f, 1, 0, -106, w - 160, 2); }
            return p.rectTransform;
        }
        public static Slider Kaydirici(Transform ust, string ad, float min, float max)
        {
            var r = Kutu(ust, ad); var s = r.gameObject.AddComponent<Slider>(); var bg = Resim(r, "Zemin", "UI/UI_Dugme", A(Mor, .9f), true); bg.rectTransform.Dolu(0, 14, 0, 14); bg.pixelsPerUnitMultiplier = 5;
            var fa = Kutu(r, "Alan").Dolu(0, 14, 0, 14); var f = Resim(fa, "Dolu", "UI/UI_Dugme", Altin); f.rectTransform.Dolu(); f.pixelsPerUnitMultiplier = 5; var ha = Kutu(r, "TutamacAlani").Dolu(14, 0, 14, 0); var h = Resim(ha, "Tutamac", "UI/UI_Daire", Yazi, true); h.rectTransform.sizeDelta = new Vector2(34, 0);
            s.fillRect = f.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.minValue = min; s.maxValue = max; s.value = max; var n = s.navigation; n.mode = Navigation.Mode.None; s.navigation = n; return s;
        }
        public static Canvas Tuval(string ad, int sira)
        {
            var g = new GameObject(ad, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); g.layer = 5; var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = sira;
            var s = g.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f; return c;
        }
        /// <summary>Bileşenin özel (SerializeField) alanlarını ada göre bağlar; yanlış adda hata verir.</summary>
        public static void Bagla(Object hedef, params object[] adDeger)
        {
            var so = new SerializedObject(hedef);
            for (int i = 0; i < adDeger.Length; i += 2)
            {
                var p = so.FindProperty((string)adDeger[i]); if (p == null) throw new Exception($"{hedef.GetType().Name}.{adDeger[i]} alanı yok"); var v = adDeger[i + 1];
                if (v is Array dizi) { p.arraySize = dizi.Length; for (int k = 0; k < dizi.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = (Object)dizi.GetValue(k); }
                else { p.objectReferenceValue = (Object)v; if (v is Object o && o && !p.objectReferenceValue) throw new Exception($"{hedef.GetType().Name}.{adDeger[i]}: tür uymadı"); }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
