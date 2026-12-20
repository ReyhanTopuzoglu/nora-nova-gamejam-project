using UnityEngine;
using UnityEngine.Events;

namespace DilekAgaci
{
    /// <summary>
    /// Sahnenin saati. Her hareket yalnızca bu zamana göre hesaplanır: Edit modunda "Önizleme" kaydırıcısıyla
    /// istenen an görülebilir, video kaydı da Play Mode ile birebir aynı çıkar.
    /// </summary>
    [ExecuteAlways]
    public class AgacSekans : MonoBehaviour
    {
        [Range(0.25f, 2f), Tooltip("Bütün sahnenin oynatma hızı.")] public float hiz = 1f;
        public bool baslangictaOynat = true;
        [Tooltip("Bitince başa döner. Kapalıyken ağaç esintide yaşamaya devam eder ve Bitti olayı bir kez çağrılır.")] public bool dongu = false;
        [Header("Son geçiş")]
        [Tooltip("Geçişin başlangıcı, kurdelenin varışından kaç saniye önce.")] public float gecisOnce = .9f;
        public float gecisSuresi = 1.1f;
        [Range(0, 1), Tooltip("Renkli geçişin opaklığı. 0: renk geçişi yok, sonunda ağaç sahnesi görünür kalır.")] public float gecisOpakligi = 0f;
        public Color gecisRengi = new Color(.93f, .70f, .86f);
        [Tooltip("Kurdele geçtikten sonra bekleme.")] public float bekleme = .2f;
        [HideInInspector] public float onizleme = 0f;
        public UnityEvent bitti;
        [Header("Bağlantılar")]
        public AgacRuzgar ruzgar;
        public AgacKopukler kopukler;
        public AgacAnaKurdele anaKurdele;
        public AgacKamera kamera;
        public SpriteRenderer gecis;
        public AgacKurdele[] kurdeleler = new AgacKurdele[0];

        public float Zaman { get; private set; }
        public bool Oynuyor { get; private set; }
        public float Sure => (anaKurdele ? anaKurdele.Bitis : 10f) + (gecisOpakligi > 0 ? gecisSuresi - gecisOnce : 0) + bekleme;

        void Start() { if (Application.isPlaying && baslangictaOynat) Oynat(); }
        public void Oynat() { Zaman = 0; Oynuyor = true; }
        public void Duraklat() => Oynuyor = false;

        void Update()
        {
            if (!Application.isPlaying) { Evaluate(Mathf.Clamp(onizleme, 0, Sure)); return; }
            if (Oynuyor)
            {
                bool once = Zaman < Sure; Zaman += Time.deltaTime * hiz;
                if (once && Zaman >= Sure) { bitti?.Invoke(); if (dongu) Zaman = 0; }
            }
            Evaluate(Zaman);
        }

        public void Evaluate(float t)
        {
            if (!ruzgar) return;
            ruzgar.Evaluate(t);
            if (kamera) kamera.Evaluate(t);
            if (kopukler) kopukler.Evaluate(ruzgar);
            foreach (var k in kurdeleler) if (k) k.Evaluate(ruzgar);
            if (!anaKurdele) return;
            anaKurdele.Evaluate(t, ruzgar);
            if (!gecis) return;
            var c = gecisRengi; c.a = gecisOpakligi * Mathf.SmoothStep(0, 1, (t - anaKurdele.Bitis + gecisOnce) / Mathf.Max(.05f, gecisSuresi));
            gecis.color = c; gecis.enabled = c.a > .001f;
        }
    }
}
