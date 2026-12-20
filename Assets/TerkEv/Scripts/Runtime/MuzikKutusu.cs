using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Nora.TerkEv
{
    /// <summary>
    /// Antika müzik kutusu. E ile göz önüne gelir, fareyle döndürülür, kapağı açılıp kapanır. Kapak açılınca bozuk ezgi bir kez çalar, zemberek boşalır.
    /// Q, sağ tık ya da ESC ile komodine döner. Kapak açık bırakılırsa ezgi odada çalmayı sürdürür.
    /// </summary>
    public class MuzikKutusu : Etkilesimli
    {
        public const string Kimlik = "MuzikKutusu";
        public enum Durum { Yerinde, Geliyor, Incelemede, Donuyor, Alindi }
        [Header("Yanına alma")]
        [Tooltip("Açıksa kutu bakıldıktan sonra yerine dönmez, oyuncuyla gelir ve çalmayı sürdürür")] public bool alinir;
        [Tooltip("Kutunun içinde durduğu çekmece (isteğe bağlı)")] public Cekmece cekmece; [Tooltip("Ezgi bitince yeniden başlamadan önceki sessizlik (sn)")] public float tekrarArasi = 3f;
        [Header("Parçalar")]
        [Tooltip("Göz önüne gelen parça. Merkezi kutunun ortasında.")] public Transform govde; public Transform kapak, silindir, kol;
        [Header("İnceleme")]
        public float uzaklik = 0.46f; public Vector2 uzaklikSiniri = new Vector2(0.34f, 0.62f);
        [Tooltip("Göz önüne gelince ilk duruşu (kameraya göre)")] public Vector3 ilkAci = new Vector3(-24f, 24f, 0f);
        [Tooltip("Kapak açılınca kutu öne eğilir, içindeki düzenek görünür (derece)")] public float kapakEgimi = 24f; public float donmeHizi = 0.28f; public float gecisSuresi = 0.65f;
        [Tooltip("Yalnızca inceleme sırasında yanan, kameraya bağlı zayıf ışık")] public Light incelemeIsigi; public float isikGucu = 0.35f;
        [Tooltip("Arka planı yumuşatan görüntü ayarı")] public Volume incelemeGoruntusu;
        [Header("Kapak")]
        public float acikAci = 106f; public float kapakSuresi = 0.75f;
        [Header("Ses")]
        public AudioSource ezgi, efekt; public AudioClip kapakAc, kapakKapa;

        public Durum Simdi { get; private set; }
        public bool KapakAcik { get; private set; }
        /// <summary>0 kapalı, 1 tam açık.</summary>
        public float KapakOrani { get; private set; }
        /// <summary>Yanına alındıktan sonra M ile durdurulup sürdürülür.</summary>
        public bool Caliyor { get; private set; }
        public override string Ipucu => alinir ? "Müzik kutusunu al" : "İncele";
        public override bool Etkin => base.Etkin && Simdi == Durum.Yerinde && (!cekmece || cekmece.Aciklik > 0.7f);
        float sessizlik;

        OyuncuEtkilesimi kim; Vector3 evKonum; Quaternion evDonus, cevirme, sonDonus; Vector3 sonKonum; float t, mesafe, ezgiSesi; bool calindi;

        void Awake() { evKonum = govde.localPosition; evDonus = govde.localRotation; ezgiSesi = ezgi.volume; if (incelemeIsigi) incelemeIsigi.enabled = false; if (incelemeGoruntusu) incelemeGoruntusu.weight = 0f; }

        public override void Etkiles(OyuncuEtkilesimi o)
        {
            kim = o; o.KontroluKapat(); Simdi = Durum.Geliyor; t = 0f; mesafe = uzaklik; cevirme = Quaternion.identity; sonKonum = govde.position; sonDonus = govde.rotation;
        }
        /// <summary>Kutu göz önünden çantaya iner; ezgi artık oyuncunun yanından gelir.</summary>
        void CantayaKoy()
        {
            Simdi = Durum.Alindi; Hava(0f); foreach (var r in govde.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var c in govde.GetComponentsInChildren<Collider>()) c.enabled = false;
            govde.SetParent(kim.kamera.transform, true); govde.localScale = Vector3.one; ezgi.spatialBlend = 0f; ezgi.volume = ezgiSesi; Caliyor = KapakAcik; if (!KapakAcik) ezgi.Stop(); kim.KontroluAc(); kim.envanter.Ekle(Kimlik); kim.arayuz.Mesaj("M: Müziği durdur / sürdür");
        }
        void YanindaCal(float dt)
        {
            var kl = Keyboard.current; if (kl != null && kl.mKey.wasPressedThisFrame && !kim.KontrolKapali) { Caliyor = !Caliyor; if (Caliyor) { ezgi.UnPause(); if (!ezgi.isPlaying) ezgi.Play(); sessizlik = 0f; } else ezgi.Pause(); }
            if (!Caliyor || ezgi.isPlaying) return; sessizlik += dt; if (sessizlik > tekrarArasi) { sessizlik = 0f; ezgi.Stop(); ezgi.time = 0f; ezgi.Play(); }
        }
        public void KapagiCevir()
        {
            KapakAcik = !KapakAcik; calindi = false; efekt.PlayOneShot(KapakAcik ? kapakAc : kapakKapa);
            if (Simdi == Durum.Incelemede) YaziGoster();
        }
        public void Birak() { if (Simdi != Durum.Incelemede) return; Simdi = Durum.Donuyor; t = 0f; sonKonum = govde.position; sonDonus = govde.rotation; kim.arayuz.IncelemeYazisi(null); }
        void YaziGoster() => kim.arayuz.IncelemeYazisi("Fare: Döndür      E: " + (KapakAcik ? "Kapağı kapat" : "Kapağı aç") + (alinir ? "      Q: Yanına al" : "      Q: Bırak"));

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (Simdi == Durum.Alindi) { YanindaCal(dt); return; } KapakVeEzgi(dt); if (Simdi == Durum.Yerinde) return;
            var k = kim.kamera.transform; Vector3 goz = k.position + k.forward * mesafe; Quaternion durus = k.rotation * cevirme * Quaternion.Euler(ilkAci.x - kapakEgimi * Mathf.SmoothStep(0f, 1f, KapakOrani), ilkAci.y, ilkAci.z);
            t = Mathf.Min(1f, t + dt / gecisSuresi); float s = Mathf.SmoothStep(0f, 1f, t);
            switch (Simdi)
            {
                case Durum.Geliyor:
                    Koy(Vector3.Lerp(sonKonum, goz, s) + Vector3.up * (0.05f * Mathf.Sin(s * Mathf.PI)), Quaternion.Slerp(sonDonus, durus, s)); Hava(s);
                    if (t >= 1f) { Simdi = Durum.Incelemede; if (alinir && !KapakAcik) KapagiCevir(); else YaziGoster(); }
                    break;
                case Durum.Incelemede:
                    var f = Mouse.current; var kl = Keyboard.current;
                    if (f != null)
                    {
                        Vector2 d = Vector2.ClampMagnitude(f.delta.ReadValue(), 120f) * donmeHizi; cevirme = Quaternion.AngleAxis(-d.x, Vector3.up) * Quaternion.AngleAxis(d.y, Vector3.right) * cevirme;
                        mesafe = Mathf.Clamp(mesafe - Mathf.Clamp(f.scroll.ReadValue().y, -1f, 1f) * 0.03f, uzaklikSiniri.x, uzaklikSiniri.y);
                    }
                    float y = 1f - Mathf.Exp(-16f * dt); Koy(Vector3.Lerp(govde.position, goz, y), Quaternion.Slerp(govde.rotation, durus, y));
                    if ((kl != null && kl.eKey.wasPressedThisFrame) || (f != null && f.leftButton.wasPressedThisFrame)) KapagiCevir();
                    else if ((kl != null && (kl.qKey.wasPressedThisFrame || kl.escapeKey.wasPressedThisFrame)) || (f != null && f.rightButton.wasPressedThisFrame)) Birak();
                    break;
                case Durum.Donuyor when alinir:
                    Koy(Vector3.Lerp(sonKonum, k.position + k.forward * 0.3f - k.up * 0.34f, s), sonDonus); govde.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, s); Hava(1f - s);
                    if (t >= 1f) CantayaKoy();
                    break;
                case Durum.Donuyor:
                    var p = govde.parent; Koy(Vector3.Lerp(sonKonum, p.TransformPoint(evKonum), s) + Vector3.up * (0.05f * Mathf.Sin(s * Mathf.PI)), Quaternion.Slerp(sonDonus, p.rotation * evDonus, s)); Hava(1f - s);
                    if (t >= 1f) { govde.SetLocalPositionAndRotation(evKonum, evDonus); Simdi = Durum.Yerinde; kim.KontroluAc(); }
                    break;
            }
        }
        void Koy(Vector3 p, Quaternion q) => govde.SetPositionAndRotation(p, q);
        void Hava(float a) { if (incelemeIsigi) { incelemeIsigi.enabled = a > 0.001f; incelemeIsigi.intensity = isikGucu * a; } if (incelemeGoruntusu) incelemeGoruntusu.weight = a; }

        void KapakVeEzgi(float dt)
        {
            float hedef = KapakAcik ? 1f : 0f;
            if (KapakOrani != hedef)
            {
                KapakOrani = Mathf.MoveTowards(KapakOrani, hedef, dt / kapakSuresi); float e = Mathf.SmoothStep(0f, 1f, KapakOrani);
                if (KapakAcik) e += 0.035f * Mathf.Sin(KapakOrani * Mathf.PI * 3f) * KapakOrani * (1f - KapakOrani) * 4f;    // menteşe hafifçe takılır
                kapak.localRotation = Quaternion.Euler(acikAci * e, 0f, 0f);
            }
            if (KapakAcik && !calindi && KapakOrani > 0.45f) { calindi = true; ezgi.volume = ezgiSesi; ezgi.Play(); }
            if (!ezgi.isPlaying) return;
            if (!KapakAcik) { ezgi.volume = Mathf.MoveTowards(ezgi.volume, 0f, ezgiSesi * dt / 0.35f); if (ezgi.volume <= 0f) ezgi.Stop(); }
            float hiz = Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(0.6f, 0.95f, ezgi.time / ezgi.clip.length));               // zemberek boşaldıkça yavaşlar
            silindir.Rotate(Vector3.right, -38f * hiz * dt, Space.Self); kol.Rotate(Vector3.right, 70f * hiz * dt, Space.Self);
        }
    }
}
