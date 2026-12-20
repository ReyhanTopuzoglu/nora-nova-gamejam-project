using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Nora.YananEv
{
    /// <summary>Merdiven olayı. 1) Yaklaşınca kiriş inler, toz dökülür. 2) İlk basamaktan çıkmaya kalkınca kirişler koparak merdivenin üstüne düşer,
    /// sekip oturur ve yolu kapatır. Bir kez çalışır. Düşüş animasyonla yürütülür: her seferinde aynı yere oturur.</summary>
    public class KirisOlayi : MonoBehaviour
    {
        public enum Durum { Bekliyor, Uyardi, Dusuyor, Kapandi }

        [Serializable] public class Parca
        {
            public Transform cisim;
            [Tooltip("Merdiven üstündeki son duruş (bu nesneye göre)")] public Vector3 sonKonum; public Vector3 sonDonus;
            [Tooltip("Kopma anı ve düşüş süresi (sn)")] public float gecikme, sure = 0.62f;
            [Tooltip("Kopmadan önce sarkma (m, derece)")] public float sarkma = 0.07f, sarkmaAcisi = 4f;
            [Tooltip("Çarpınca sekme yüksekliği (m)")] public float sekme = 0.12f;
            [Range(0f, 1f)] public float sarsinti = 0.5f; public bool anaKiris;
            [NonSerialized] public Vector3 ilkKonum; [NonSerialized] public Quaternion ilkDonus;
        }

        [Header("Bağlantılar")]
        public OyuncuKontrol oyuncu; public OyuncuKamera kamera; public YanginSesleri ortamSesi; public AudioSource kirisSesi;
        public Parca[] parcalar;
        [Tooltip("Yolu kapatan görünmez gövde; kirişlerin doldurduğu hacmi kaplar")] public Collider engel;
        [Tooltip("Kırılınca gizlenen sağlam korkuluklar ve yerine gelen kırıklar")] public GameObject[] kirilinceGizle, kirilincaAc;
        [Header("Tetikleme")]
        public Collider uyariAlani, cikisAlani;
        [Header("Efektler")]
        public ParticleSystem[] uyariEfektleri, carpmaEfektleri; public AlevGrubu[] sonrakiAlevler; public AtesIsigi sonrakiIsik;
        [Header("Sesler")]
        public AudioClip gerilme, kopma, carpma, dokuntu;
        [Range(0f, 1f)] public float gerilmeSesi = 0.75f, kopmaSesi = 0.7f, carpmaSesi = 0.7f;
        [Header("Zamanlama")]
        [Tooltip("Kopma çatırtısı ile düşüş arası (sn)")] public float kopmaBeklemesi = 0.28f;
        [Tooltip("Kopma anında oyuncunun irkilip geri bastığı yol (m) ve süresi (sn)")] public float geriBasma = 1.25f, geriBasmaSuresi = 0.75f;
        public UnityEvent kirisDustu;

        public Durum Simdi { get; private set; } = Durum.Bekliyor;
        public int DususSayisi { get; private set; }

        void Awake()
        {
            foreach (var p in parcalar) { p.ilkKonum = p.cisim.localPosition; p.ilkDonus = p.cisim.localRotation; }
            engel.enabled = false; foreach (var g in kirilincaAc) g.SetActive(false);
            foreach (var a in sonrakiAlevler) a.guc = 0f; if (sonrakiIsik) sonrakiIsik.carpan = 0f;
        }

        void Update()
        {
            if (Simdi == Durum.Dusuyor || Simdi == Durum.Kapandi) return;
            Vector3 p = oyuncu.transform.position + Vector3.up * 0.3f;
            if (Simdi == Durum.Bekliyor && uyariAlani.bounds.Contains(p)) Uyar();
            if (cikisAlani.bounds.Contains(p)) StartCoroutine(Dusur());
        }

        void Uyar()
        {
            Simdi = Durum.Uyardi; kirisSesi.PlayOneShot(gerilme, gerilmeSesi); foreach (var e in uyariEfektleri) e.Play(); kamera.Sars(0.22f);
        }

        IEnumerator Dusur()
        {
            if (Simdi == Durum.Bekliyor) Uyar();
            Simdi = Durum.Dusuyor; DususSayisi++;
            engel.enabled = true;                       // oyuncu düşüş sürerken altından koşup geçemesin
            ortamSesi.Kis(0.3f, 2.6f); kirisSesi.PlayOneShot(kopma, kopmaSesi); foreach (var e in uyariEfektleri) e.Play(); kamera.Sars(0.3f);
            oyuncu.HareketCarpani = 0f; oyuncu.Sendele(Vector3.back * Mathf.Clamp(oyuncu.transform.position.z - transform.position.z - 2.1f, 0f, geriBasma), geriBasmaSuresi);

            float t = 0f; bool ses = false; var carpti = new bool[parcalar.Length]; float bitis = 0f;
            foreach (var p in parcalar) bitis = Mathf.Max(bitis, kopmaBeklemesi + p.gecikme + p.sure + 0.75f);
            while (t < bitis)
            {
                t += Time.deltaTime;
                for (int i = 0; i < parcalar.Length; i++)
                {
                    var p = parcalar[i]; Yerlestir(p, t - kopmaBeklemesi - p.gecikme, t / (kopmaBeklemesi + p.gecikme));
                    if (!carpti[i] && t >= kopmaBeklemesi + p.gecikme + p.sure)
                    {
                        carpti[i] = true; kamera.Sars(p.sarsinti);
                        if (p.anaKiris)
                        {
                            foreach (var g in kirilinceGizle) g.SetActive(false); foreach (var g in kirilincaAc) g.SetActive(true);
                            foreach (var e in carpmaEfektleri) e.Play(); kirisSesi.PlayOneShot(dokuntu, 0.4f);
                        }
                    }
                    // çarpma sesi vuruştan 20 ms önce başlar (dosyanın başındaki sessizlik kadar)
                    if (!ses && p.anaKiris && t >= kopmaBeklemesi + p.gecikme + p.sure - 0.02f) { ses = true; kirisSesi.PlayOneShot(carpma, carpmaSesi); }
                }
                float a = Mathf.InverseLerp(bitis - 1.1f, bitis, t); foreach (var g in sonrakiAlevler) g.guc = Mathf.SmoothStep(0f, 1f, a); if (sonrakiIsik) sonrakiIsik.carpan = a;
                oyuncu.HareketCarpani = Mathf.InverseLerp(kopmaBeklemesi + 0.7f, kopmaBeklemesi + 1.4f, t);
                yield return null;
            }
            foreach (var p in parcalar) p.cisim.SetLocalPositionAndRotation(p.sonKonum, Quaternion.Euler(p.sonDonus));
            oyuncu.HareketCarpani = 1f; Simdi = Durum.Kapandi; kirisDustu.Invoke();
        }

        static void Yerlestir(Parca p, float t, float on)
        {
            Quaternion son = Quaternion.Euler(p.sonDonus); Vector3 sark = p.ilkKonum + Vector3.down * p.sarkma; Quaternion sarkD = Quaternion.Slerp(p.ilkDonus, son, p.sarkmaAcisi / Mathf.Max(1f, Quaternion.Angle(p.ilkDonus, son)));
            if (t <= 0f) { float u = Mathf.Clamp01(on); u *= u; p.cisim.SetLocalPositionAndRotation(Vector3.Lerp(p.ilkKonum, sark, u), Quaternion.Slerp(p.ilkDonus, sarkD, u)); return; }
            if (t < p.sure)
            {   // serbest düşüş: yükseklik t² ile, dönüş biraz erken başlar (önce bir ucu kopar)
                float u = t / p.sure, y = u * u; Vector3 k = Vector3.Lerp(sark, p.sonKonum, Mathf.SmoothStep(0f, 1f, u)); k.y = Mathf.Lerp(sark.y, p.sonKonum.y, y);
                p.cisim.SetLocalPositionAndRotation(k, Quaternion.Slerp(sarkD, son, Mathf.Pow(u, 1.45f))); return;
            }
            float v = t - p.sure, h = 0f, d = 0f;      // iki kısa, sönen sekme
            if (v < 0.26f) { float q = v / 0.26f; h = 4f * q * (1f - q) * p.sekme; d = Mathf.Sin(q * Mathf.PI) * 3.2f; } else if (v < 0.42f) { float q = (v - 0.26f) / 0.16f; h = 4f * q * (1f - q) * p.sekme * 0.28f; d = -Mathf.Sin(q * Mathf.PI) * 1f; }
            p.cisim.SetLocalPositionAndRotation(p.sonKonum + Vector3.up * h, son * Quaternion.Euler(0f, d * 0.4f, d));
        }

        void OnDrawGizmosSelected()
        {
            if (uyariAlani) { Gizmos.color = Color.yellow; Gizmos.DrawWireCube(uyariAlani.bounds.center, uyariAlani.bounds.size); }
            if (cikisAlani) { Gizmos.color = Color.red; Gizmos.DrawWireCube(cikisAlani.bounds.center, cikisAlani.bounds.size); }
        }
    }
}
