using System;
using System.Collections;
using UnityEngine;

namespace LetheGolu
{
    /// <summary>
    /// Nora'nın hareketi. Nora yalnız duraklar arasında gider; her atlayış bir taşın tam ortasında biter, bu yüzden suya düşemez.
    /// Kinematik Rigidbody2D zemindeki yeri, çocuk nesnedeki görsel ise atlayışın yüksekliğini taşır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class NoraHareketi : MonoBehaviour
    {
        public Durak bulundugu; public SpriteRenderer gorsel, golge;
        [Tooltip("Her yön için 2 bekleme + 4 yürüme karesi")] public Sprite[] on, yan, arka;
        [Tooltip("Bir atlayışın süresi (sn)")] public float atlamaSuresi = .4f;
        [Tooltip("En kısa atlayışın yüksekliği (piksel)")] public float atlamaYuksekligi = 9;
        [Tooltip("Kıyıda yürüme hızı (piksel/sn)")] public float yurumeHizi = 46;

        /// <summary>Oyuncu denetimi. Hafıza oyunu bitmeden açılmaz.</summary>
        public bool Acik { get; set; }
        public bool Hareketli { get; private set; }
        public int AtlamaSayisi { get; private set; }
        public float Yukseklik { get; private set; }
        public event Action<Durak> Kondu; public event Action<Durak> Havalandi;

        Rigidbody2D govde; Vector2 bakis = Vector2.right; int kare; float sayac;

        void Awake() { govde = GetComponent<Rigidbody2D>(); transform.position = bulundugu.Nokta; }
        public void Bak(Vector2 y) { if (y != Vector2.zero) bakis = y; }

        void Update()
        {
            if (Acik && !Hareketli) { var y = Girdi.Hareket; if (y != Vector2.zero) { var h = bulundugu.Sec(y); if (h) StartCoroutine(Git(h)); else Bak(y); } }
            if (!Hareketli) { sayac += Time.deltaTime * 1.6f; kare = (int)sayac % 2; }
        }

        /// <summary>Komşu durağa yürür ya da atlar.</summary>
        public IEnumerator Git(Durak h)
        {
            Hareketli = true; Vector2 a = bulundugu.Nokta, b = h.Nokta, f = b - a; float boy = f.magnitude * Girdi.PPU; Bak(Mathf.Abs(f.x) >= Mathf.Abs(f.y) * .8f ? new Vector2(Mathf.Sign(f.x), 0) : new Vector2(0, Mathf.Sign(f.y)));
            var bekle = new WaitForFixedUpdate(); bool atla = !(bulundugu.kara && h.kara);
            if (!atla)
            {
                float sure = boy / yurumeHizi; for (float t = 0; t < sure; t += Time.fixedDeltaTime) { kare = 2 + (int)(t * 8) % 4; govde.MovePosition(Vector2.Lerp(a, b, t / sure)); yield return bekle; }
            }
            else
            {
                kare = 1; for (float t = 0; t < .07f; t += Time.fixedDeltaTime) yield return bekle;   // kısa çömelme
                Havalandi?.Invoke(bulundugu); AtlamaSayisi++; float yuk = (atlamaYuksekligi + boy * .1f) / Girdi.PPU;
                for (float t = 0; t < 1; t += Time.fixedDeltaTime / atlamaSuresi)
                {
                    kare = 3; Yukseklik = 4 * t * (1 - t) * yuk; govde.MovePosition(Vector2.Lerp(a, b, Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), .5f))); yield return bekle;
                }
                Yukseklik = 0;
            }
            govde.MovePosition(b); bulundugu = h; yield return bekle;
            if (atla) { kare = 1; Kondu?.Invoke(h); for (float t = 0; t < .09f; t += Time.fixedDeltaTime) yield return bekle; }
            sayac = 0; Hareketli = false;
        }

        void LateUpdate()
        {
            var k = bakis.x != 0 ? yan : bakis.y > 0 ? arka : on; gorsel.sprite = k[kare]; gorsel.flipX = bakis.x < 0;
            gorsel.transform.position = Girdi.Oturt(transform.position + Vector3.up * Yukseklik); golge.transform.position = Girdi.Oturt(transform.position);
            golge.color = new Color(1, 1, 1, Yukseklik > .3f ? .55f : 1);
        }
    }
}
