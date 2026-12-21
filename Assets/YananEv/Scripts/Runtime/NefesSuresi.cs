using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nora.YananEv
{
    /// <summary>
    /// Nefes süresi. Oyuncu kontrolü devralınca 10 saniye sayar; sayaç ekranın üstünde sade bir halka olarak görünür.
    /// Süre ilerledikçe duman ağırlaşır (kararan kenarlar, hafif bulanıklık, soluk renkler, ara ara sarsılan bakış).
    /// Süre dolunca kontrol kapanır, Nora kapıya döner ve sendeleyerek çıkar, ekran kararır. Sahne tek başına oynuyorsa
    /// iç ses cümlesi siyah ekranda yazılır; görsel roman cümleyi kendi satırıyla gösterir.
    /// Merdivendeki kiriş olayına dokunmaz: süre kiriş düşerken dolarsa çıkış düşüş bitince başlar.
    /// </summary>
    public class NefesSuresi : MonoBehaviour
    {
        public enum Durum { Bekliyor, Sayiyor, Cikiyor, Bitti }

        /// <summary>Görsel roman sahneyi açınca true yapar: sayaç ancak Baslat() ile başlar ve iç ses yazısı gösterilmez.</summary>
        public static bool DisaridanYonetilir;

        [Header("Bağlantılar")]
        public OyuncuKontrol oyuncu; public OyuncuKamera kamera; public YanginSesleri ortamSesi; public KirisOlayi kiris;
        [Header("Süre")]
        [Min(1f)] public float sure = 10f;
        [Header("Çıkış")]
        [Tooltip("Giriş kapısının önü; Nora süre dolunca buraya döner ve yürür")] public Vector3 kapi = new Vector3(0.2f, 0f, 0.4f);
        public float donusSuresi = 1.1f, yuruyusSuresi = 2.0f, kararmaSuresi = 1.6f;
        [TextArea] public string icSes = "Çıkmak zorunda kaldım... Duman çok boğucuydu.";
        [Tooltip("Boşsa sahnedeki ilk TMP yazısınınki, o da yoksa Unity'nin yerleşik yazı tipi")] public TMP_FontAsset yaziTipi;

        [Header("Tik tak (süre azaldıkça hızlanır ve belirginleşir)")]
        public AudioClip tik; public AudioClip tak;
        [Tooltip("İki vuruş arası (sn): sayımın başında ve sonunda")] public Vector2 tikAralik = new Vector2(1f, 0.2f);
        [Tooltip("Ses düzeyi: sayımın başında ve sonunda")] public Vector2 tikSesi = new Vector2(0.4f, 0.8f);

        public event Action SureDoldu, CikisBitti;
        /// <summary>Son sayımın başlangıçtan dolmaya süresi (sn; testler okur, sahne kapandıktan sonra da).</summary>
        public static float SonOlcum = -1f;
        /// <summary>Son sayımda çalan vuruşların anları (başlangıçtan sn; testler okur, sahne kapandıktan sonra da).</summary>
        public static readonly System.Collections.Generic.List<float> SonTikler = new System.Collections.Generic.List<float>();
        public Durum Simdi { get; private set; } = Durum.Bekliyor;
        public float Kalan { get; private set; }
        public float BaslamaZamani { get; private set; } = -1f;
        public float DolmaZamani { get; private set; } = -1f;
        /// <summary>Ekrandaki sayı ve iç ses yazısı (testler için).</summary>
        public string Sayi => sayiYazisi != null ? sayiYazisi() : null;
        public string GorunenIcSes => icSesGrup && icSesGrup.alpha > 0.9f ? icSesMetni : null;

        static readonly Color Krem = new Color(0.97f, 0.9f, 0.8f), Kor = new Color(1f, 0.5f, 0.32f), Zemin = new Color(0.09f, 0.06f, 0.14f, 0.5f);
        CanvasGroup sayacGrup, icSesGrup; Image halka, kararti; RectTransform sayac; Func<string> sayiYazisi; Action<string, Color> sayiYaz; string icSesMetni;
        Volume hava; float soluk;

        // vuruşlar kareye değil ses saatine bağlıdır: biraz önceden planlanır, oyun bir an takılsa da ritim aksamaz
        const float TikOnce = 0.4f; readonly AudioSource[] tikKaynak = new AudioSource[6]; readonly System.Collections.Generic.List<(float an, double dsp)> tikPlan = new System.Collections.Generic.List<(float, double)>(); float sonrakiTik; double ilkTik;

        void Awake() { Kalan = sure; HavayiKur(); for (int i = 0; i < tikKaynak.Length; i++) { var k = tikKaynak[i] = gameObject.AddComponent<AudioSource>(); k.playOnAwake = false; k.spatialBlend = 0f; } }
        void Start()
        {   // görsel romanın içinde açılınca onun yazı tipi kullanılır (sahnedeki ilk TMP yazısınınki)
            if (!yaziTipi) foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.font) { yaziTipi = t.font; break; }
            ArayuzuKur();
        }
        void OnDestroy() { if (hava && hava.sharedProfile) Destroy(hava.sharedProfile); }

        /// <summary>Sayacı başlatır (görsel roman, kendi geçişi bitince çağırır). Bir kez çalışır.</summary>
        public void Baslat()
        {
            if (Simdi != Durum.Bekliyor) return;
            Simdi = Durum.Sayiyor; Kalan = sure; BaslamaZamani = Time.time; sonrakiTik = 0f; tikPlan.Clear(); SonTikler.Clear();
        }

        void Update()
        {
            if (!halka) return;
            if (Simdi == Durum.Bekliyor && !DisaridanYonetilir && oyuncu && oyuncu.isActiveAndEnabled && !oyuncu.ImlecSerbest) Baslat();
            if (Simdi == Durum.Sayiyor)
            {
                // Esc ile imleç bırakılınca oyun durmuş sayılır; sayaç da bekler
                // Kalan saatten okunur (kare kare toplanmaz): başlangıçtan bu yana geçen oyun süresi. Esc ile imleç bırakılınca
                // oyun durmuş sayılır ve başlangıç ileri kayar, sayaç bekler.
                if (oyuncu.ImlecSerbest) { BaslamaZamani += Time.deltaTime; TikleriGeriAl(); }
                Kalan = Mathf.Clamp(sure - (Time.time - BaslamaZamani), 0f, sure);
                if (Kalan <= 0f) { Simdi = Durum.Cikiyor; DolmaZamani = Time.time; SonOlcum = DolmaZamani - BaslamaZamani; SureDoldu?.Invoke(); StartCoroutine(Cik()); }
                else if (!oyuncu.ImlecSerbest) TikTak(sure - Kalan);
            }
            Goster();
        }

        /// <summary>Sayım sürerken sırayla tik ve tak. Aralık geçen süreyle kısalır, ses belirginleşir; süre dolunca biter.</summary>
        void TikTak(float gecen)
        {
            if (!tik) return;
            while (sonrakiTik < sure && sonrakiTik <= gecen + TikOnce)
            {
                int n = tikPlan.Count; float g = sonrakiTik / sure; double simdi = AudioSettings.dspTime, an = Math.Max(simdi, simdi + sonrakiTik - gecen);
                if (n > 0) an = Math.Max(an, tikPlan[n - 1].dsp + Mathf.Lerp(tikAralik.x, tikAralik.y, tikPlan[n - 1].an / sure) * 0.9);   // takılmadan sonra vuruşlar üst üste binmesin
                var k = tikKaynak[n % tikKaynak.Length]; k.clip = tak && n % 2 == 1 ? tak : tik; k.volume = Mathf.Lerp(tikSesi.x, tikSesi.y, g); k.PlayScheduled(an);
                if (n == 0) ilkTik = an; tikPlan.Add((sonrakiTik, an)); SonTikler.Add((float)(an - ilkTik)); sonrakiTik += Mathf.Lerp(tikAralik.x, tikAralik.y, g);
            }
        }
        /// <summary>Esc ile durunca henüz çalmamış vuruşları geri alır; sayaç sürünce yeniden planlanırlar.</summary>
        void TikleriGeriAl()
        {
            while (tikPlan.Count > 0 && tikPlan[^1].dsp > AudioSettings.dspTime) { int n = tikPlan.Count - 1; tikKaynak[n % tikKaynak.Length].Stop(); sonrakiTik = tikPlan[n].an; tikPlan.RemoveAt(n); SonTikler.RemoveAt(n); }
        }

        void Goster()
        {
            float g = Simdi == Durum.Bekliyor ? 0f : 1f - Kalan / sure;      // geçen pay
            int s = Mathf.CeilToInt(Kalan - 0.0001f); float son = Mathf.InverseLerp(3.5f, 0f, Kalan);
            Color c = Color.Lerp(Krem, Kor, son); sayiYaz(s.ToString(), c); halka.color = c; halka.fillAmount = Kalan / sure;
            float nabiz = son > 0f && Simdi == Durum.Sayiyor ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 1.4f)) * 0.07f * son : 0f; sayac.localScale = Vector3.one * (1f + nabiz);
            float hedef = Simdi == Durum.Sayiyor ? 1f : 0f; sayacGrup.alpha = Mathf.MoveTowards(sayacGrup.alpha, hedef, Time.unscaledDeltaTime * (hedef > 0 ? 2.5f : 1.5f));

            // duman: ilk yarı neredeyse temiz, sonra kenarlar kararır, görüş bulanıklaşır; nefes gibi hafifçe gelip gider
            float yuk = Simdi == Durum.Sayiyor ? Mathf.SmoothStep(0f, 0.85f, Mathf.InverseLerp(0.35f, 1f, g)) : Simdi == Durum.Bekliyor ? 0f : 1f;
            soluk = Mathf.MoveTowards(soluk, yuk, Time.deltaTime * 0.8f);
            hava.weight = Mathf.Clamp01(soluk * (1f + 0.09f * Mathf.Sin(Time.time * 2.6f)));
            if (Simdi == Durum.Sayiyor && g > 0.55f && kamera && Time.time > sonSarsinti) { sonSarsinti = Time.time + UnityEngine.Random.Range(1.6f, 2.8f); kamera.Sars(0.12f + 0.1f * g); }
        }
        float sonSarsinti;

        IEnumerator Cik()
        {
            while (kiris && kiris.Simdi == KirisOlayi.Durum.Dusuyor) yield return null;   // kiriş düşüşü yarıda kesilmesin
            oyuncu.Kilitli = true; oyuncu.OtomatikGirdi = Vector2.zero; if (kamera) kamera.Sars(0.3f);
            float y0 = oyuncu.transform.eulerAngles.y, e0 = oyuncu.Egim, t = 0f, kararmaBasi = donusSuresi * 0.75f, toplam = Mathf.Max(donusSuresi + yuruyusSuresi, kararmaBasi + kararmaSuresi);
            bool kisildi = false;
            while (t < toplam)
            {
                t += Time.deltaTime;
                Vector3 d = kapi - oyuncu.transform.position; d.y = 0f; float yon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float u = Mathf.SmoothStep(0f, 1f, t / donusSuresi), sendele = Mathf.Sin(t * 4.3f) * 3f * Mathf.Clamp01(t - donusSuresi * 0.5f);
                oyuncu.BakisAyarla(Mathf.LerpAngle(y0, yon, u) + sendele, Mathf.Lerp(e0, 9f, u) + Mathf.Sin(t * 2.7f) * 2.5f);
                bool yuru = t > donusSuresi * 0.6f && d.magnitude > 0.45f; oyuncu.OtomatikGirdi = yuru ? new Vector2(0f, 0.8f) : Vector2.zero;
                if (t > kararmaBasi && !kisildi) { kisildi = true; if (ortamSesi) ortamSesi.Kis(0.2f, 60f); }
                kararti.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, (t - kararmaBasi) / kararmaSuresi));
                yield return null;
            }
            oyuncu.OtomatikGirdi = Vector2.zero; kararti.color = Color.black;
            if (!DisaridanYonetilir && !string.IsNullOrEmpty(icSes))
            {
                yield return new WaitForSeconds(0.5f);
                for (float a = 0; a < 1f; a += Time.deltaTime / 0.8f) { icSesGrup.alpha = a; yield return null; }
                icSesGrup.alpha = 1f; yield return new WaitForSeconds(3.6f);
            }
            Simdi = Durum.Bitti; CikisBitti?.Invoke();
        }

        // ------------------------------------------------------------ arayüz ve hava
        void ArayuzuKur()
        {
            var cv = new GameObject("NefesArayuzu", typeof(Canvas), typeof(CanvasScaler)); cv.transform.SetParent(transform, false); var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 45;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            // üstte ortada: koyu yuvarlak zemin, ince halka (süre azaldıkça boşalır), ortasında kalan saniye
            sayac = Yeni("Sayac", cv.transform); sayac.anchorMin = sayac.anchorMax = sayac.pivot = new Vector2(0.5f, 1f); sayac.anchoredPosition = new Vector2(0, -38); sayac.sizeDelta = new Vector2(104, 104); sayacGrup = sayac.gameObject.AddComponent<CanvasGroup>(); sayacGrup.alpha = 0f; sayacGrup.blocksRaycasts = false;
            var halkaS = HalkaSprite(); Resim("Zemin", sayac, DaireSprite(), Zemin); Resim("HalkaIz", sayac, halkaS, new Color(1f, 1f, 1f, 0.16f));
            halka = Resim("Halka", sayac, halkaS, Krem); halka.type = Image.Type.Filled; halka.fillMethod = Image.FillMethod.Radial360; halka.fillOrigin = (int)Image.Origin360.Top; halka.fillClockwise = false;
            var sy = Yeni("Sayi", sayac); Doldur(sy); sy.anchoredPosition = new Vector2(0, 1);
            if (yaziTipi) { var t = sy.gameObject.AddComponent<TextMeshProUGUI>(); t.font = yaziTipi; t.fontSize = 46; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; sayiYaz = (s, r) => { t.text = s; t.color = r; }; sayiYazisi = () => t.text; }
            else { var t = sy.gameObject.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = 40; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; sayiYaz = (s, r) => { t.text = s; t.color = r; }; sayiYazisi = () => t.text; }

            // çıkışta kararan perde ve (tek başına oynarken) iç ses yazısı
            kararti = Resim("Kararti", cv.transform, null, new Color(0, 0, 0, 0)); Doldur(kararti.rectTransform);
            var ic = Yeni("IcSes", cv.transform); Doldur(ic); icSesGrup = ic.gameObject.AddComponent<CanvasGroup>(); icSesGrup.alpha = 0f; icSesGrup.blocksRaycasts = false; icSesMetni = icSes;
            var iy = Yeni("Yazi", ic); iy.anchorMin = iy.anchorMax = iy.pivot = new Vector2(0.5f, 0.5f); iy.sizeDelta = new Vector2(1400, 200);
            if (yaziTipi) { var t = iy.gameObject.AddComponent<TextMeshProUGUI>(); t.font = yaziTipi; t.fontSize = 50; t.fontStyle = FontStyles.Italic; t.alignment = TextAlignmentOptions.Center; t.color = Krem; t.text = icSes; t.raycastTarget = false; }
            else { var t = iy.gameObject.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = 46; t.fontStyle = FontStyle.Italic; t.alignment = TextAnchor.MiddleCenter; t.color = Krem; t.text = icSes; t.raycastTarget = false; }
        }

        void HavayiKur()
        {
            var g = new GameObject("NefesHavasi"); g.transform.SetParent(transform, false); hava = g.AddComponent<Volume>(); hava.isGlobal = true; hava.priority = 20; hava.weight = 0f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.name = "NefesHavasi (çalışırken)";
            var v = p.Add<Vignette>(true); v.intensity.Override(0.56f); v.smoothness.Override(0.62f); v.color.Override(new Color(0.1f, 0.03f, 0.015f));
            var a = p.Add<ColorAdjustments>(true); a.saturation.Override(-28f); a.postExposure.Override(-0.1f);
            var d = p.Add<DepthOfField>(true); d.mode.Override(DepthOfFieldMode.Gaussian); d.gaussianStart.Override(0.4f); d.gaussianEnd.Override(3.2f); d.gaussianMaxRadius.Override(1.1f); d.highQualitySampling.Override(true);
            hava.sharedProfile = p;
        }

        static RectTransform Yeni(string ad, Transform p) { var r = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); return r; }
        static void Doldur(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static Image Resim(string ad, Transform p, Sprite s, Color c) { var r = Yeni(ad, p); Doldur(r); var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i; }
        static Sprite DaireSprite() => Ciz((x) => Mathf.Clamp01(62f - x));
        static Sprite HalkaSprite() => Ciz((x) => Mathf.Clamp01(Mathf.Min(x - 51.5f, 57.5f - x) + 0.5f));
        /// <summary>128 piksellik, kenarı yumuşatılmış yuvarlak doku (dosya olarak kaydedilmez).</summary>
        static Sprite Ciz(Func<float, float> alfa)
        {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)); px[y * N + x] = new Color32(255, 255, 255, (byte)(alfa(r) * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
