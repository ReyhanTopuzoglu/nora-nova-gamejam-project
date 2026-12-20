using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LumiLabirent
{
    /// <summary>
    /// Sağ üstteki küçük harita ve tıklanınca açılan büyük hali. Yapılmamış görevler kırmızı, Nora altın rengidir.
    /// Gizli çiçekli geçitler bulunana kadar haritada duvar görünür.
    /// </summary>
    public class HaritaPaneli : MonoBehaviour
    {
        public RectTransform kucukPanel, buyukPanel; public RawImage kucuk, buyuk;
        public Color yolRengi = new Color32(206, 182, 226, 255), duvarRengi = new Color32(84, 62, 116, 255), bahceRengi = new Color32(36, 32, 72, 255), gorevRengi = new Color32(255, 56, 72, 255), noraRengi = new Color32(255, 222, 120, 255);
        public bool Acik => buyukPanel.gameObject.activeSelf;
        /// <summary>Haritada kırmızı görünen görev sayısı.</summary>
        public int KalanGorev { get; private set; }

        /// <summary>Eve varmadan önce bitmesi gereken görevlerden kalanlar: kırmızı ipuçları ve sembol kapısı.</summary>
        public int EvdenOnceKalan { get { int n = 0; for (int i = 0; i < gorevler.Count - 1; i++) if (!gorevler[i].bitti()) n++; return n; } }

        class Isaret { public RectTransform k, b; public Vector2 yer; public System.Func<bool> bitti; }
        readonly List<Isaret> gorevler = new List<Isaret>(); Isaret nora; HaritaVerisi h; Texture2D doku; CicekliGecit[] gecitler; SembolKapisi kapi; string acik = "";

        void Start()
        {
            h = HaritaVerisi.Oku(Resources.Load<TextAsset>("harita").text);
            doku = new Texture2D(h.genislik, h.yukseklik, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; kucuk.texture = buyuk.texture = doku;
            gecitler = FindObjectsByType<CicekliGecit>(FindObjectsSortMode.None); kapi = FindFirstObjectByType<SembolKapisi>(); Boya();
            foreach (var i in FindObjectsByType<IpucuNesnesi>(FindObjectsSortMode.None)) if (i.gorev) Ekle(i.transform.position, () => i.Incelendi);
            Ekle(kapi.transform.position, () => kapi.Acildi); /* ev her zaman son sırada: EvdenOnceKalan onu saymaz */ Ekle(FindFirstObjectByType<HedefKapisi>().transform.position, () => OyunYoneticisi.Ornek.Durum >= OyunDurumu.Gecis && OyunYoneticisi.Ornek.Durum != OyunDurumu.Harita);
            nora = Yeni(noraRengi); Goster(false); buyukPanel.gameObject.SetActive(false);
        }
        void OnDestroy() { if (doku) Destroy(doku); }
        void Ekle(Vector2 yer, System.Func<bool> bitti) { var i = Yeni(gorevRengi); i.yer = yer; i.bitti = bitti; gorevler.Add(i); }
        Isaret Yeni(Color c) => new Isaret { k = Nokta(kucuk, 3, c), b = Nokta(buyuk, 9, c) };
        static RectTransform Nokta(RawImage ust, int boy, Color c)
        {
            RectTransform K(Transform u, float b, Color r) { var i = new GameObject("Isaret") { layer = 5 }.AddComponent<Image>(); i.transform.SetParent(u, false); i.color = r; i.raycastTarget = false; i.rectTransform.sizeDelta = Vector2.one * b; return i.rectTransform; }
            var d = K(ust.transform, boy + 2, new Color32(34, 14, 44, 255)); d.anchorMin = d.anchorMax = Vector2.zero; K(d, boy, c); return d;
        }

        void Boya()
        {
            for (int y = 0; y < h.yukseklik; y++) for (int x = 0; x < h.genislik; x++)
                { char c = h.Al(x, y); doku.SetPixel(x, y, c == '.' || acik.IndexOf(c) >= 0 ? yolRengi : c == ' ' ? bahceRengi : duvarRengi); }
            doku.Apply();
        }

        public void Goster(bool a) { if (kucukPanel.gameObject.activeSelf != a) kucukPanel.gameObject.SetActive(a); }
        public void Ac(bool a) { buyukPanel.gameObject.SetActive(a); Yerlestir(); }
        public bool KucukUstunde(Vector2 ekran) => kucukPanel.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(kucukPanel, ekran);

        void LateUpdate()
        {
            string a = kapi.Acildi ? "K" : ""; foreach (var g in gecitler) if (g.Acildi) a += g.name[g.name.Length - 1];
            if (a.Length != acik.Length) { acik = a; Boya(); }
            Yerlestir();
        }
        void Yerlestir()
        {
            if (nora == null) return; KalanGorev = 0; nora.yer = OyunYoneticisi.Ornek.oyuncu.transform.position;
            foreach (var g in gorevler) { bool kalan = !g.bitti(); if (kalan) KalanGorev++; g.k.gameObject.SetActive(kalan); g.b.gameObject.SetActive(kalan); Koy(g); }
            Koy(nora); nora.b.localScale = Vector3.one * (Mathf.Sin(Time.unscaledTime * 5) > 0 ? 1 : .8f);
        }
        void Koy(Isaret i) { i.k.anchoredPosition = Konum(kucuk, i.yer); i.b.anchoredPosition = Konum(buyuk, i.yer); }
        Vector2 Konum(RawImage r, Vector2 p) { var b = r.rectTransform.sizeDelta; return new Vector2(Mathf.Floor(p.x / h.genislik * b.x) + .5f, Mathf.Floor(p.y / h.yukseklik * b.y) + .5f); }
    }
}
