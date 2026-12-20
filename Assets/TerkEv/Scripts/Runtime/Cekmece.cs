using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Tek bir çekmece: E ile kayarak açılır ve kapanır. Her çekmece kendi başına çalışır.</summary>
    public class Cekmece : Etkilesimli
    {
        [Tooltip("Tam açılınca yerel kayma (m)")] public Vector3 acilma = new Vector3(0f, 0f, 0.29f);
        public float sure = 0.6f;
        public AudioSource ses; public AudioClip[] acSesleri, kapaSesleri;

        public bool Acik { get; private set; }
        /// <summary>0 kapalı, 1 tam açık.</summary>
        public float Aciklik { get; private set; }
        public override string Ipucu => Acik ? "Çekmeceyi kapat" : "Çekmeceyi aç";
        Vector3 kapali;
        void Awake() => kapali = transform.localPosition;

        public override void Etkiles(OyuncuEtkilesimi o)
        {
            Acik = !Acik; var l = Acik ? acSesleri : kapaSesleri; if (!ses || l == null || l.Length == 0) return;
            ses.pitch = Random.Range(0.94f, 1.05f); ses.Stop(); ses.clip = l[Random.Range(0, l.Length)]; ses.Play();
        }
        void Update()
        {
            float h = Acik ? 1f : 0f; if (Aciklik == h) return;
            Aciklik = Mathf.MoveTowards(Aciklik, h, Time.deltaTime / sure);
            float e = Aciklik * Aciklik * (3f - 2f * Aciklik); Vector3 p = kapali + acilma * e;
            p.x += 0.0025f * Mathf.Sin(Aciklik * 21f) * Aciklik * (1f - Aciklik) * 4f;      // aşınmış kızakta hafif yalpa
            transform.localPosition = p;
        }
    }
}
