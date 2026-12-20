using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Çekmecedeki eski anahtar. Çekmece açılmadan alınamaz; alınınca ele gelir, envantere geçer ve sahneden kalkar.</summary>
    public class Anahtar : Etkilesimli
    {
        public string kimlik = "CikisAnahtari"; public string mesaj = "Eski bir anahtar buldun.";
        [Tooltip("Anahtarın içinde durduğu çekmece")] public Cekmece cekmece;
        public Transform model; public AudioSource ses; public AudioClip alma; public float sure = 0.55f;
        public bool Alindi { get; private set; }
        public override string Ipucu => "Anahtarı al";
        public override bool Etkin => base.Etkin && !Alindi && (!cekmece || cekmece.Aciklik > 0.7f);

        OyuncuEtkilesimi kim; Vector3 p0; Quaternion q0; float t;
        public override void Etkiles(OyuncuEtkilesimi o)
        {
            Alindi = true; kim = o; p0 = model.position; q0 = model.rotation; if (ses) ses.PlayOneShot(alma);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }
        void LateUpdate()
        {
            if (!Alindi) return; t += Time.deltaTime / sure; float s = Mathf.SmoothStep(0f, 1f, t); var k = kim.kamera.transform;
            model.SetPositionAndRotation(Vector3.Lerp(p0, k.position + k.forward * 0.26f - k.up * 0.1f, s), Quaternion.Slerp(q0, k.rotation * Quaternion.Euler(-70f, 25f, 0f), s)); model.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, s);
            if (t < 1f) return;
            kim.envanter.Ekle(kimlik); kim.arayuz.Mesaj(mesaj); gameObject.SetActive(false);
        }
    }
}
