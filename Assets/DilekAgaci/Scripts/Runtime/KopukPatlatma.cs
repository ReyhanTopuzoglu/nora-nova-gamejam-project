using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DilekAgaci
{
    /// <summary>Sabun köpüklerine tıklanınca patlatır: ses, minik damlalar ve açılan bir halka. Patlayan köpük bir süre sonra yeniden büyür.</summary>
    public class KopukPatlatma : MonoBehaviour
    {
        public AgacKopukler kopukler; public Camera kamera; public AudioSource ses; public AudioClip[] patlama = new AudioClip[0];
        public Sprite damla, halka; public Material malzeme;
        [Range(0, 1)] public float sesDuzeyi = .7f;
        [Tooltip("Patlayan köpük kaç saniye sonra yeniden büyümeye başlasın. 0: geri gelmez.")] public float geriGelme = 6f;
        [Tooltip("Yeniden büyüme süresi.")] public float buyume = 1.6f;
        public int Patlayan { get; private set; }
        class Parca { public SpriteRenderer r; public Vector3 hiz; public float yas, omur, boy; public bool halka; }
        readonly List<Parca> parcalar = new List<Parca>(); readonly Dictionary<AgacKopukler.Kopuk, float> bekleyen = new Dictionary<AgacKopukler.Kopuk, float>(); readonly List<AgacKopukler.Kopuk> liste = new List<AgacKopukler.Kopuk>();

        void Update()
        {
            float dt = Time.deltaTime; AgacKopukler.Kopuk uzerinde = null;
            if (Imlec(out var p, out bool basti) && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject())) { uzerinde = Bul(p); if (basti && uzerinde != null) Patlat(uzerinde); }
            foreach (var k in kopukler.kopukler) k.vurgu = Mathf.MoveTowards(k.vurgu, k == uzerinde ? 1 : 0, dt * 6);
            liste.Clear(); liste.AddRange(bekleyen.Keys);
            foreach (var k in liste)
            {
                float y = bekleyen[k] += dt; if (geriGelme <= 0 || y < geriGelme) continue;
                float x = Mathf.Clamp01((y - geriGelme) / Mathf.Max(.1f, buyume)); k.boy = Mathf.SmoothStep(.05f, 1, x) + .05f * Mathf.Sin(x * Mathf.PI); k.resim.enabled = true; if (x >= 1) { k.boy = 1; bekleyen.Remove(k); }
            }
            for (int i = parcalar.Count - 1; i >= 0; i--)
            {
                var a = parcalar[i]; a.yas += dt; float u = a.yas / a.omur; if (u >= 1) { Destroy(a.r.gameObject); parcalar.RemoveAt(i); continue; }
                if (a.halka) { a.r.transform.localScale = Vector3.one * (a.boy * (1 + .28f * Mathf.Sqrt(u))); a.r.color = new Color(1, .93f, 1, .8f * (1 - u) * (1 - u)); }
                else { a.hiz *= Mathf.Exp(-2.6f * dt); a.hiz += Vector3.down * (2.4f * dt); a.r.transform.position += a.hiz * dt; a.r.transform.localScale = Vector3.one * (a.boy * (1 - .6f * u)); var c = a.r.color; c.a = 1 - u * u; a.r.color = c; }
            }
        }
        static bool Imlec(out Vector2 p, out bool basti)
        {
            var t = Touchscreen.current; if (t != null && t.primaryTouch.press.isPressed) { p = t.primaryTouch.position.ReadValue(); basti = t.primaryTouch.press.wasPressedThisFrame; return true; }
            var m = Mouse.current; if (m != null) { p = m.position.ReadValue(); basti = m.leftButton.wasPressedThisFrame; return true; }
            p = default; basti = false; return false;
        }
        static float Yaricap(AgacKopukler.Kopuk k) => k.yaricap / AgacRuzgar.PPU * k.nesne.parent.lossyScale.x;
        /// <summary>Ekrandaki noktanın altında en önde duran köpük.</summary>
        public AgacKopukler.Kopuk Bul(Vector2 ekran)
        {
            AgacKopukler.Kopuk en = null; int sira = int.MinValue;
            foreach (var k in kopukler.kopukler)
            {
                if (!k.resim || !k.resim.enabled || k.boy < .6f || k.resim.sortingOrder < sira) continue; var w = k.nesne.position; var s = kamera.WorldToScreenPoint(w); if (s.z <= 0) continue;
                float r = Mathf.Abs(kamera.WorldToScreenPoint(w + Vector3.right * Yaricap(k)).x - s.x); if (((Vector2)s - ekran).sqrMagnitude <= r * r) { en = k; sira = k.resim.sortingOrder; }
            }
            return en;
        }
        public void Patlat(AgacKopukler.Kopuk k)
        {
            if (!k.resim.enabled) return; k.resim.enabled = false; k.boy = .05f; bekleyen[k] = 0; Patlayan++; float r = Yaricap(k); int sira = k.resim.sortingOrder + 1; var w = k.nesne.position;
            if (ses && patlama.Length > 0) { ses.pitch = Mathf.Lerp(1.25f, .8f, Mathf.InverseLerp(.15f, .8f, r)) * Random.Range(.94f, 1.06f); ses.PlayOneShot(patlama[Random.Range(0, patlama.Length)], sesDuzeyi * Mathf.Lerp(.6f, 1, Mathf.InverseLerp(.15f, .8f, r))); }
            Ekle(halka, w, Vector3.zero, .34f, 2 * r, sira, true, Color.white); int n = Mathf.RoundToInt(Mathf.Lerp(9, 26, Mathf.InverseLerp(.15f, .8f, r)));
            for (int i = 0; i < n; i++)
            {
                float a = (i + Random.value) / n * Mathf.PI * 2; var y = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); var c = Color.Lerp(new Color(1, .82f, .95f), i % 3 == 0 ? new Color(.72f, .86f, 1) : new Color(1, .92f, .8f), Random.value);
                Ekle(damla, w + y * (r * Random.Range(.82f, 1)), y * (Random.Range(.5f, 1.5f) * (.5f + r)), Random.Range(.4f, .85f), Random.Range(.035f, .09f) * (.8f + r), sira, false, c);
            }
        }
        void Ekle(Sprite s, Vector3 w, Vector3 hiz, float omur, float boy, int sira, bool hal, Color c)
        {
            var g = new GameObject(hal ? "Halka" : "Damla"); g.transform.SetParent(transform, false); g.transform.position = w; g.transform.localScale = Vector3.one * boy; var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sharedMaterial = malzeme; r.sortingOrder = sira; r.color = c;
            parcalar.Add(new Parca { r = r, hiz = hiz, omur = omur, boy = boy, halka = hal });
        }
    }
}
