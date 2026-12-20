using System.Collections;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>
    /// A mekaniği: duvar gibi görünen yerde salkımların ardındaki dar geçit.
    /// Yaklaşınca çiçekler kıpırdar ve parıltı sızar; E ile çiçekler iki yana açılır, çarpışma kalkar.
    /// </summary>
    public class CicekliGecit : Etkilesimli
    {
        public SpriteRenderer cicek, gecitZemini;
        public Collider2D engel;
        public float fisiltiMesafesi = 4.5f, acilmaSuresi = 1.1f;
        public bool Acildi { get; private set; }
        public override bool Etkin => !Acildi;

        Transform oyuncu; Vector3 ilk; float sonrakiParilti, sonrakiBaloncuk;

        void Start()
        {
            oyuncu = OyunYoneticisi.Ornek.oyuncu.transform; ilk = cicek.transform.localPosition;
            gecitZemini.enabled = false; sonrakiBaloncuk = Time.time + Random.value * 2;
        }

        void Update()
        {
            Vector2 p = transform.position; float m = Vector2.Distance(oyuncu.position, p);
            if (m < 12 && Time.time > sonrakiBaloncuk)   // uzaktan fark edilen ipucu
            {
                sonrakiBaloncuk = Time.time + Random.Range(1.3f, 2.8f);
                EfektYoneticisi.Ornek.Baloncuk(p + new Vector2(Random.Range(-1f, 1f), .3f), kucuk: true);
            }
            if (Acildi) return;
            bool yakin = m < fisiltiMesafesi;
            cicek.transform.localPosition = ilk + (yakin ? Vector3.right * (Mathf.Round(Mathf.Sin(Time.time * 5f) * 1.3f) / 16f) : Vector3.zero);
            if (yakin && Time.time > sonrakiParilti)
            {
                sonrakiParilti = Time.time + Random.Range(.25f, .6f);
                EfektYoneticisi.Ornek.Parilti(p + new Vector2(Random.Range(-.8f, .8f), Random.Range(0f, 1.2f)), 1, .1f);
            }
        }

        public override void Etkiles() { if (!Acildi) StartCoroutine(Ac()); }

        IEnumerator Ac()
        {
            Acildi = true; gecitZemini.enabled = true; SesYoneticisi.Ornek.CicekAcilma();
            var e = EfektYoneticisi.Ornek; Vector2 p = transform.position;
            var sol = Yari(true); var sag = Yari(false); cicek.enabled = false;
            e.Parilti(p + Vector2.up, 18, 1.4f);
            for (int i = 0; i < 7; i++) e.Baloncuk(p + new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 1.5f)), i % 2 == 0);
            for (float t = 0; t < 1; t += Time.deltaTime / acilmaSuresi)
            {
                float k = Mathf.Round(Mathf.SmoothStep(0, 1, t) * 13) / 16f;
                sol.localPosition = ilk + Vector3.left * k; sag.localPosition = ilk + Vector3.right * k;
                if (Random.value < .2f) e.Parilti(p + new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 2f)), 1, .4f);
                yield return null;
            }
            engel.enabled = false;
        }

        /// <summary>Salkım sprite'ının bir yarısını ayrı çizer.</summary>
        Transform Yari(bool sol)
        {
            var s = cicek.sprite; var r = s.rect; float w = Mathf.Floor(r.width / 2);
            var parca = sol ? new Rect(r.x, r.y, w, r.height) : new Rect(r.x + w, r.y, r.width - w, r.height);
            float merkez = (s.pivot.x - (sol ? 0 : w)) / parca.width;
            var g = new GameObject(sol ? "SolSalkim" : "SagSalkim").AddComponent<SpriteRenderer>();
            g.transform.SetParent(cicek.transform.parent, false); g.transform.localPosition = ilk;
            g.sprite = Sprite.Create(s.texture, parca, new Vector2(merkez, 0), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            g.sharedMaterial = cicek.sharedMaterial; g.sortingLayerID = cicek.sortingLayerID; g.sortingOrder = cicek.sortingOrder + 1;
            return g.transform;
        }
    }
}
