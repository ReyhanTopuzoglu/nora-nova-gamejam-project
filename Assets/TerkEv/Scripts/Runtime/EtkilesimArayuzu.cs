using UnityEngine;
using UnityEngine.UI;

namespace Nora.TerkEv
{
    /// <summary>Sade ekran yazıları: nişan noktası, "E" göstergesi, kısa mesaj, inceleme tuşları, alınan anahtarın simgesi ve sahne geçişi perdesi.</summary>
    public class EtkilesimArayuzu : MonoBehaviour
    {
        public Envanter envanter; [Tooltip("Müzik kutusu alınınca beliren simge (isteğe bağlı)")] public CanvasGroup cantaMuzik; public Graphic nokta; public CanvasGroup gosterge, mesaj, inceleme, canta; public Text gostergeYazi, mesajYazi, incelemeYazi; public Image perde;
        public float mesajSuresi = 2.2f;
        public string GorunenMesaj => kalan > 0f ? kaynak : null;
        public string GorunenGosterge { get; private set; }
        public bool IncelemeAcik { get; private set; }
        float kalan; string kaynak;

        void Awake() { foreach (var g in new[] { gosterge, mesaj, inceleme, canta, cantaMuzik }) if (g) g.alpha = 0f; Perde(0f); }
        void OnEnable() { envanter.Eklendi += CantaGoster; }
        void OnDisable() { envanter.Eklendi -= CantaGoster; }
        void CantaGoster(string k) { if (k == MuzikKutusu.Kimlik) muzikte = true; else cantada = true; }
        bool cantada, muzikte;

        public void Gosterge(string yazi) { GorunenGosterge = yazi; if (yazi == null) return; yazi = NoraDili.Dil.T(yazi); if (gostergeYazi.text != yazi) gostergeYazi.text = yazi; }
        public void Mesaj(string yazi, float sure) { Mesaj(yazi); kalan = sure; }
        public void Mesaj(string yazi) { kaynak = yazi; mesajYazi.text = NoraDili.Dil.T(yazi); kalan = mesajSuresi; }
        public void IncelemeYazisi(string yazi) { IncelemeAcik = yazi != null; if (yazi != null) incelemeYazi.text = NoraDili.Dil.T(yazi); }
        public void Perde(float a) { var c = perde.color; c.a = a; perde.color = c; perde.enabled = a > 0.001f; }

        void Update()
        {
            float dt = Time.deltaTime; kalan -= dt;
            Sol(gosterge, GorunenGosterge != null, dt * 7f); Sol(mesaj, kalan > 0f, dt * 4f); Sol(inceleme, IncelemeAcik, dt * 4f); Sol(canta, cantada, dt * 2f); if (cantaMuzik) Sol(cantaMuzik, muzikte, dt * 2f);
            var n = nokta.color; n.a = Mathf.MoveTowards(n.a, IncelemeAcik ? 0f : GorunenGosterge != null ? 0.9f : 0.28f, dt * 4f); nokta.color = n;
        }
        static void Sol(CanvasGroup g, bool ac, float hiz) { float h = ac ? 1f : 0f; if (g.alpha != h) g.alpha = Mathf.MoveTowards(g.alpha, h, hiz); }
    }
}
