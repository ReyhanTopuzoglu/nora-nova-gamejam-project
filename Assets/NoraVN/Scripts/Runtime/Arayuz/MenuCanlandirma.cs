using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>
    /// Giriş ekranına hareket hissi: Nora'nın iki yanında yükselen baloncuklar (ara sıra patlar), sarmaşıktan süzülen mor yapraklar,
    /// başlıktaki yıldızlarda altın pırıltı, havada ışık zerreleri ve aşağıda ağır ağır kayan pus. Görselin kendisine dokunmaz;
    /// her şey üstünde, tıklamayı geçiren ayrı bir katmandır. Konumlar 1920x1080 görsele göredir.
    /// </summary>
    public class MenuCanlandirma : MonoBehaviour
    {
        [SerializeField] Sprite baloncuk, yaprak, pirilti, zerre, pus;
        [SerializeField, Tooltip("Başlıktaki yıldızlar ve gökteki birkaç nokta (piksel, sol alttan).")] Vector2[] yildizlar = { new Vector2(432, 952), new Vector2(500, 962), new Vector2(453, 758), new Vector2(1505, 1040), new Vector2(1120, 820) };
        class Parca { public RectTransform r; public Image i; public Vector2 v; public float dogus, omur, boy, faz, don, patla = -1; public int tur; }
        readonly List<Parca> parcalar = new List<Parca>(); readonly List<RectTransform> puslar = new List<RectTransform>();
        float sonrakiBaloncuk = .4f, sonrakiYaprak, sonrakiPirilti = .8f, saat;
        /// <summary>Ekrandaki parçacık sayısı (testler okur).</summary>
        public int Sayi => parcalar.Count;

        void Start()
        {
            for (int k = 0; k < 2; k++) { var p = Yeni(pus, new Vector2(1250 + k * 420, 30 + k * 30), new Vector2(1100, 260), new Color(.95f, .86f, 1, .07f)); puslar.Add(p.rectTransform); }
            for (int k = 0; k < 16; k++) Zerre(Random.Range(0f, 9f));   // açılışta havada zaten ışık olsun
            for (int k = 0; k < 3; k++) Baloncuk(Random.Range(150f, 800f));
        }
        Image Yeni(Sprite s, Vector2 yer, Vector2 boy, Color c)
        {
            var g = new GameObject(s ? s.name : "Parca", typeof(RectTransform)); var i = g.AddComponent<Image>(); i.sprite = s; i.raycastTarget = false; i.color = c; i.preserveAspect = true;
            var r = i.rectTransform; r.SetParent(transform, false); r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(.5f, .5f); r.sizeDelta = boy; r.anchoredPosition = yer; return i;
        }
        Parca Ekle(int tur, Sprite s, Vector2 yer, float boy, Color c, Vector2 v, float omur)
        {
            var i = Yeni(s, yer, Vector2.one * boy, c); var p = new Parca { r = i.rectTransform, i = i, v = v, dogus = saat, omur = omur, boy = boy, faz = Random.Range(0f, 6.3f), tur = tur, don = Random.Range(-40f, 40f) }; parcalar.Add(p); return p;
        }
        void Baloncuk(float y) { var p = Ekle(0, baloncuk, new Vector2(Random.value < .5f ? Random.Range(740f, 1050f) : Random.Range(1650f, 1890f), y), Random.Range(34f, 92f), new Color(1, 1, 1, Random.Range(.55f, .85f)), new Vector2(0, Random.Range(30f, 52f)), 60); if (Random.value < .45f) p.patla = Random.Range(520f, 1000f); }
        void Yaprak() { var c = Color.Lerp(new Color(.80f, .52f, .95f, .9f), new Color(.98f, .66f, .86f, .85f), Random.value); Ekle(1, yaprak, new Vector2(Random.Range(-40f, 1250f), 1110), Random.Range(18f, 30f), c, new Vector2(Random.Range(18f, 48f), -Random.Range(38f, 70f)), 40); }
        void Zerre(float yas) { var p = Ekle(2, zerre, new Vector2(Random.Range(700f, 1920f), Random.Range(0f, 1080f)), Random.Range(7f, 15f), new Color(1, .9f, .7f, 0), new Vector2(Random.Range(-6f, 6f), Random.Range(6f, 16f)), Random.Range(7f, 11f)); p.dogus -= yas; }
        void Pirilti() { var y = yildizlar[Random.Range(0, yildizlar.Length)]; Ekle(3, pirilti, y + Random.insideUnitCircle * 10, Random.Range(34f, 58f), new Color(1, .88f, .55f, 0), Vector2.zero, Random.Range(1.1f, 1.6f)); }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); saat += dt;
            if (saat >= sonrakiBaloncuk) { sonrakiBaloncuk = saat + Random.Range(2.2f, 4.2f); if (Say(0) < 7) Baloncuk(-70); }
            if (saat >= sonrakiYaprak) { sonrakiYaprak = saat + Random.Range(.6f, 1.3f); if (Say(1) < 14) Yaprak(); }
            if (saat >= sonrakiPirilti) { sonrakiPirilti = saat + Random.Range(.9f, 2.1f); Pirilti(); }
            if (Say(2) < 16) Zerre(0);
            for (int k = 0; k < puslar.Count; k++) { var r = puslar[k]; r.anchoredPosition = new Vector2(1250 + k * 420 + Mathf.Sin(saat * .045f + k * 2.1f) * 160, r.anchoredPosition.y); }
            for (int k = parcalar.Count - 1; k >= 0; k--)
            {
                var p = parcalar[k]; float yas = saat - p.dogus, u = yas / p.omur; var c = p.i.color; bool bitti = u >= 1;
                switch (p.tur)
                {
                    case 0:   // baloncuk: yükselir, salınır; kimi patlar
                        p.r.anchoredPosition += new Vector2(Mathf.Sin(saat * .9f + p.faz) * 14 * dt, p.v.y * dt);
                        if (p.patla > 0 && p.r.anchoredPosition.y >= p.patla) { p.patla = 0; p.dogus = saat; p.omur = .22f; p.tur = 4; }
                        bitti |= p.r.anchoredPosition.y > 1160; break;
                    case 4:   // patlama: bir anda büyüyüp söner
                        p.r.sizeDelta = Vector2.one * p.boy * (1 + .45f * u); c.a = Mathf.Min(c.a, (1 - u) * .8f); break;
                    case 1:   // yaprak: süzülür, döner, dalgalanır
                        p.r.anchoredPosition += new Vector2(p.v.x + Mathf.Sin(saat * 1.6f + p.faz) * 26, p.v.y) * dt; p.r.localEulerAngles = new Vector3(0, 0, p.faz * 57 + saat * p.don); p.r.localScale = new Vector3(Mathf.Cos(saat * 2.2f + p.faz) * .5f + .5f, 1, 1);
                        bitti |= p.r.anchoredPosition.y < -40; c.a = Mathf.Min(1, (1 - u) * 4) * Mathf.Min(1, yas * 2) * .85f; break;
                    case 2:   // ışık zerresi: ağır yükselir, yanıp söner
                        p.r.anchoredPosition += p.v * dt; c.a = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * (.45f + .3f * Mathf.Sin(saat * 2.3f + p.faz)); break;
                    case 3:   // yıldız pırıltısı
                        float s = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI); p.r.localScale = Vector3.one * s; p.r.localEulerAngles = new Vector3(0, 0, u * 40); c.a = s * .95f; break;
                }
                if (bitti) { Destroy(p.r.gameObject); parcalar.RemoveAt(k); continue; }
                p.i.color = c;
            }
        }
        int Say(int tur) { int n = 0; foreach (var p in parcalar) if (p.tur == tur) n++; return n; }
    }
}
