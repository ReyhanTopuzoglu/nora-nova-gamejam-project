using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Nora.TerkEv
{
    /// <summary>
    /// Kilitli kapı. Anahtarı yoksa kol oynar, kapı yerinde sarsılır, "Kapı kilitli." yazar. "Gerekli Anahtar" boşsa hiç açılmaz.
    /// Doğru anahtar envanterdeyse anahtar kilide girer, döner, kapı gerçek menteşesinden açılır.
    /// </summary>
    public class Kapi : Etkilesimli
    {
        [Tooltip("Bu kapıyı açan anahtarın kimliği. Boş: bu kapının anahtarı yok.")] public string gerekliAnahtar = "";
        [Tooltip("Açıksa anahtar istemeden açılır. Yapboz bitince KilidiAc ile açılır.")] public bool kilitsiz;
        public Transform kanat, kol; [Tooltip("Kilit açılırken görünen anahtar (yalnız çıkış kapısında)")] public Transform takilanAnahtar;
        public float acilmaAcisi = -104f, acilmaSuresi = 2.7f, kolAcisi = 34f;
        public string kilitliMesaji = "Kapı kilitli.";
        public AudioSource ses; public AudioClip[] kilitli; public AudioClip kilitAcilma, acilmaSesi;
        [Tooltip("Kapı aralanmaya başlayınca (ışık, parçacık)")] public UnityEvent aciliyor;

        public bool Acik { get; private set; }
        public bool Mesgul { get; private set; }
        public int DenemeSayisi { get; private set; }
        public override string Ipucu => "Kapıyı aç";
        public override bool Etkin => base.Etkin && !Mesgul && !Acik;

        void Awake() { if (takilanAnahtar) takilanAnahtar.gameObject.SetActive(false); }
        public override void Etkiles(OyuncuEtkilesimi o) => StartCoroutine(kilitsiz || o.envanter.Var(gerekliAnahtar) ? Ac() : Kilitli(o));

        /// <summary>Kilidi uzaktan açar (TabloYapboz.tamamlandi buna bağlı). Kapı yine E ile açılır.</summary>
        public void KilidiAc() { if (kilitsiz) return; kilitsiz = true; if (ses) { ses.spatialBlend = 0.25f; ses.maxDistance = 30f; ses.pitch = 1f; ses.PlayOneShot(kilitAcilma); } }

        IEnumerator Kilitli(OyuncuEtkilesimi o)
        {
            Mesgul = true; DenemeSayisi++; o.arayuz.Mesaj(kilitliMesaji); ses.pitch = Random.Range(0.95f, 1.04f); ses.PlayOneShot(kilitli[DenemeSayisi % kilitli.Length]);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.14f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.52f) / 0.22f)); Kol(k);
                float z = t - 0.2f, s = z > 0f && z < 0.4f ? Mathf.Abs(Mathf.Sin(z / 0.13f * Mathf.PI)) * Mathf.Exp(-z * 5f) : 0f; kanat.localRotation = Quaternion.Euler(0f, -0.55f * s, 0f); yield return null;
            }
            Kol(0f); kanat.localRotation = Quaternion.identity; Mesgul = false;
        }

        IEnumerator Ac()
        {
            Mesgul = true; ses.pitch = 1f; if (!kilitsiz) ses.PlayOneShot(kilitAcilma);
            if (takilanAnahtar)
            {
                takilanAnahtar.gameObject.SetActive(true); Vector3 p = takilanAnahtar.localPosition; Quaternion q = takilanAnahtar.localRotation;
                for (float t = 0f; t < 1.45f; t += Time.deltaTime)
                {
                    float gir = Mathf.SmoothStep(0f, 1f, t / 0.5f), don = Mathf.SmoothStep(0f, 1f, (t - 0.75f) / 0.45f);
                    takilanAnahtar.localPosition = p + Vector3.back * (0.11f * (1f - gir)); takilanAnahtar.localRotation = q * Quaternion.Euler(0f, 0f, -180f * don); yield return null;
                }
                takilanAnahtar.localPosition = p; takilanAnahtar.localRotation = q * Quaternion.Euler(0f, 0f, -180f);
            }
            for (float t = 0f; t < 0.28f; t += Time.deltaTime) { Kol(Mathf.SmoothStep(0f, 1f, t / 0.25f)); yield return null; }
            ses.PlayOneShot(acilmaSesi); aciliyor?.Invoke();
            for (float t = 0f; t < acilmaSuresi; t += Time.deltaTime)
            {
                float u = t / acilmaSuresi, e = u * u * (3f - 2f * u); e = Mathf.Lerp(e, 1f - (1f - u) * (1f - u), 0.35f);
                kanat.localRotation = Quaternion.Euler(0f, acilmaAcisi * e, 0f); Kol(1f - Mathf.SmoothStep(0f, 1f, u * 5f)); yield return null;
            }
            kanat.localRotation = Quaternion.Euler(0f, acilmaAcisi, 0f); Kol(0f); Acik = true; Mesgul = false;
        }
        void Kol(float k) { if (kol) kol.localRotation = Quaternion.Euler(0f, 0f, kolAcisi * k); }
    }
}
