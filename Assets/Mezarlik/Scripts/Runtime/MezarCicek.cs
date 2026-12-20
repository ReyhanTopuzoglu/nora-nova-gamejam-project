using System.Collections;
using Nora.TerkEv;
using UnityEngine;
using UnityEngine.Events;

namespace Nora.Mezarlik
{
    /// <summary>
    /// Nova'nın mezarı: önünden yaklaşınca "Çiçek bırak" çıkar, E ile oyuncu çömelir, elindeki buket mezarın ön taşına konur, bakış ada yükselir, sonra oyuncu kalkar.
    /// Yalnızca bir kez olur. Evdeki Etkilesimli / OyuncuEtkilesimi düzenini kullanır.
    /// </summary>
    public class MezarCicek : Etkilesimli
    {
        [Tooltip("Oyuncunun elindeki buket")] public Transform buket; public EldekiBuket el;
        [Tooltip("Buketin konacağı yer ve duruş")] public Transform birakmaYeri; [Tooltip("Çömelinen yer: yerde, yüzü mezara dönük")] public Transform durmaYeri; [Tooltip("Sonunda bakılan nokta (taştaki ad)")] public Transform adYazisi;
        public MezarlikAtmosfer atmosfer; public AudioSource ses; public AudioClip hisirti, birakma;
        [Header("Süreler (sn)")] public float comelme = 1.6f, birakmaSuresi = 1.9f, durus = 3.4f, kalkma = 1.7f;
        [Tooltip("Çömelince göz yüksekliği (m)")] public float comelmeYuksekligi = 0.98f;
        [Tooltip("Çiçek bırakılıp oyuncu kalkınca çalışır. Hikâyenin devamı buraya bağlanır.")] public UnityEvent birakildi;

        public bool Basladi { get; private set; }
        public bool Bitti { get; private set; }
        public override string Ipucu => "Çiçek bırak";
        /// <summary>Mezarın arkasından bırakılamaz: buket taşın içinden geçmesin.</summary>
        public override bool Etkin => base.Etkin && !Basladi && durmaYeri.InverseTransformPoint(goz.position).z < 1.25f;
        public Transform goz;

        public override void Etkiles(OyuncuEtkilesimi o) { if (!Basladi) StartCoroutine(Birak(o)); }

        static float Y(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
        static Quaternion Bak(Vector3 a, Vector3 b) => Quaternion.LookRotation(b - a);

        IEnumerator Birak(OyuncuEtkilesimi o)
        {
            Basladi = true; o.KontroluKapat(); var yuva = o.oyuncu.kameraYuvasi; var kam = o.kamera.transform; float goz0 = yuva.localPosition.y;
            Vector3 k0 = kam.localPosition; Quaternion kr = kam.localRotation; Vector3 p0 = yuva.position; Quaternion q0 = yuva.rotation;
            Vector3 p1 = durmaYeri.position + Vector3.up * comelmeYuksekligi; Quaternion bBuket = Bak(p1, birakmaYeri.position + Vector3.up * 0.16f), bAd = Bak(p1, Vector3.Lerp(adYazisi.position, birakmaYeri.position, 0.3f));
            if (atmosfer) atmosfer.EkEsinti = 1f; if (ses && hisirti) ses.PlayOneShot(hisirti, 0.5f);

            // çömelme
            for (float t = 0f; t < comelme; t += Time.deltaTime)
            {
                float u = Y(t / comelme); yuva.SetPositionAndRotation(Vector3.Lerp(p0, p1, u), Quaternion.Slerp(q0, bBuket, Y(t / comelme * 1.15f))); kam.localPosition = Vector3.Lerp(k0, Vector3.zero, u); kam.localRotation = Quaternion.Slerp(kr, Quaternion.identity, u); yield return null;
            }
            yuva.SetPositionAndRotation(p1, bBuket); kam.localPosition = Vector3.zero; kam.localRotation = Quaternion.identity;

            // buketi ön taşa uzatma
            el.enabled = false; buket.SetParent(null, true); Vector3 b0 = buket.position, b1 = birakmaYeri.position; Quaternion r0 = buket.rotation, r1 = birakmaYeri.rotation; Vector3 ara = Vector3.Lerp(b0, b1, 0.6f) + Vector3.up * 0.17f; bool caldi = false;
            foreach (var r in buket.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            for (float t = 0f; t < birakmaSuresi; t += Time.deltaTime)
            {
                float u = Y(t / birakmaSuresi); buket.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(b0, ara, u), Vector3.Lerp(ara, b1, u), u), Quaternion.Slerp(r0, r1, Y(t / birakmaSuresi * 1.1f)));
                if (!caldi && t > birakmaSuresi * 0.72f) { caldi = true; if (ses && birakma) ses.PlayOneShot(birakma, 0.8f); } yield return null;
            }
            buket.SetPositionAndRotation(b1, r1); buket.SetParent(birakmaYeri, true);

            // sessiz duruş: bakış çiçekten ada yükselir
            for (float t = 0f; t < durus; t += Time.deltaTime) { yuva.rotation = Quaternion.Slerp(bBuket, bAd, Y((t - 0.5f) / (durus - 1.4f))); yield return null; }
            if (atmosfer) atmosfer.EkEsinti = 0f;

            // kalkma: oyuncu çömeldiği yerde doğrulur
            Vector3 e = bAd.eulerAngles; float egim = Mathf.DeltaAngle(0f, e.x); Vector3 p2 = durmaYeri.position + Vector3.up * goz0; Quaternion son = Bak(p2, Vector3.Lerp(adYazisi.position, birakmaYeri.position, 0.42f));      // ad ve çiçek birlikte görünsün
            Vector3 se = son.eulerAngles;
            for (float t = 0f; t < kalkma; t += Time.deltaTime) { float u = Y(t / kalkma); yuva.SetPositionAndRotation(Vector3.Lerp(p1, p2, u), Quaternion.Slerp(bAd, son, u)); yield return null; }
            o.oyuncu.Yerlestir(durmaYeri.position, se.y, Mathf.DeltaAngle(0f, se.x)); yuva.localPosition = new Vector3(0f, goz0, 0f); o.KontroluAc(); Bitti = true; birakildi?.Invoke();
        }
    }
}
