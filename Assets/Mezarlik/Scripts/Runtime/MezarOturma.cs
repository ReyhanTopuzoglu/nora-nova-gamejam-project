using System.Collections;
using Nora.TerkEv;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Nora.Mezarlik
{
    /// <summary>
    /// Çiçek bırakıldıktan sonra mezarın başında oturma. E ile oturulur; otururken E "Dua oku", F ayağa kalkmadır. İstenildiği kadar yinelenebilir.
    /// Dua kaydı "dua" alanına konur. Alan boşsa dua seçeneği hiç görünmez, oturma yine çalışır.
    /// </summary>
    public class MezarOturma : Etkilesimli
    {
        public MezarCicek cicek; public MezarlikAtmosfer atmosfer; public AudioSource hisirtiKaynagi; public AudioClip hisirti;
        [Tooltip("Yerde, yüzü mezara dönük")] public Transform oturmaYeri; [Tooltip("Otururken ilk bakılan nokta")] public Transform bakisNoktasi;
        [Header("Oturma")] [Tooltip("Otururken göz yüksekliği (m)")] public float gozYuksekligi = 0.82f; public float oturmaSuresi = 2.2f, kalkmaSuresi = 1.9f; [Tooltip("Otururken sağa sola ve yukarı aşağı bakma sınırı (derece)")] public Vector2 bakisSiniri = new Vector2(75f, 32f);
        [Header("Dua")] public AudioSource duaKaynagi; [Tooltip("Fatiha suresi kaydı")] public AudioClip dua; [Range(0f, 1f)] public float duaSesi = 0.85f; [Tooltip("Dua okunurken rüzgâr ve kuş seslerinin kalacağı oran")] [Range(0f, 1f)] public float ortamKisma = 0.45f; public AudioSource[] kisilanlar;
        public UnityEvent oturdu, duaBitti, kalkti;

        public bool Oturuyor { get; private set; }
        public bool DuaOkunuyor { get; private set; }
        bool gecis; float ortam = 1f; float[] kisilanSes; float atmosferSesi;
        public override string Ipucu => "Mezar başına otur";
        public override bool Etkin => base.Etkin && cicek.Bitti && !Oturuyor && !gecis && oturmaYeri.InverseTransformPoint(cicek.goz.position).z < 1.25f;
        public override void Etkiles(OyuncuEtkilesimi o) { if (!Oturuyor && !gecis) StartCoroutine(Otur(o)); }

        void Awake() { kisilanSes = new float[kisilanlar.Length]; for (int i = 0; i < kisilanlar.Length; i++) kisilanSes[i] = kisilanlar[i].volume; atmosferSesi = atmosfer.ses; }
        void Update()
        {
            float h = DuaOkunuyor ? ortamKisma : 1f; if (Mathf.Approximately(ortam, h)) return;
            ortam = Mathf.MoveTowards(ortam, h, Time.deltaTime * 0.4f); atmosfer.ses = atmosferSesi * ortam; for (int i = 0; i < kisilanlar.Length; i++) kisilanlar[i].volume = kisilanSes[i] * ortam;
        }

        static float Y(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }

        IEnumerator Otur(OyuncuEtkilesimi o)
        {
            gecis = true; o.KontroluKapat(); o.enabled = false; o.arayuz.Gosterge(null); var yuva = o.oyuncu.kameraYuvasi; var kam = o.kamera.transform; float goz0 = yuva.localPosition.y;
            Vector3 p0 = yuva.position, k0 = kam.localPosition, p1 = oturmaYeri.position + Vector3.up * gozYuksekligi; Quaternion q0 = yuva.rotation, kr = kam.localRotation, q1 = Quaternion.LookRotation(bakisNoktasi.position - p1);
            if (hisirti) hisirtiKaynagi.PlayOneShot(hisirti, 0.45f);
            for (float t = 0f; t < oturmaSuresi; t += Time.deltaTime)
            {
                float u = Y(t / oturmaSuresi); yuva.SetPositionAndRotation(Vector3.Lerp(p0, p1, u), Quaternion.Slerp(q0, q1, Y(t / oturmaSuresi * 1.15f))); kam.localPosition = Vector3.Lerp(k0, Vector3.zero, u); kam.localRotation = Quaternion.Slerp(kr, Quaternion.identity, u); yield return null;
            }
            kam.localPosition = Vector3.zero; kam.localRotation = Quaternion.identity; gecis = false; Oturuyor = true; oturdu?.Invoke();

            // otururken: serbest ama sınırlı bakış, dua ve kalkma
            Vector3 e = q1.eulerAngles; float yon0 = e.y, egim0 = Mathf.DeltaAngle(0f, e.x); Vector2 hedef = Vector2.zero, bak = Vector2.zero, hiz = Vector2.zero; o.arayuz.IncelemeYazisi("F: Ayağa kalk"); yield return null;
            while (true)
            {
                var k = Keyboard.current; var f = Mouse.current; if (f != null) { Vector2 d = f.delta.ReadValue() * o.oyuncu.hassasiyet; hedef.x = Mathf.Clamp(hedef.x + d.x, -bakisSiniri.x, bakisSiniri.x); hedef.y = Mathf.Clamp(hedef.y - d.y, -bakisSiniri.y, bakisSiniri.y); }
                bak = Vector2.SmoothDamp(bak, hedef, ref hiz, 0.06f); yuva.SetPositionAndRotation(p1 + Vector3.up * (Mathf.Sin(Time.time * 1.1f) * 0.004f), Quaternion.Euler(egim0 + bak.y, yon0 + bak.x, 0f));
                if (DuaOkunuyor && !duaKaynagi.isPlaying && !AudioListener.pause) { DuaOkunuyor = false; duaBitti?.Invoke(); }
                o.arayuz.Gosterge(dua && !DuaOkunuyor ? "Dua oku" : null);
                if (k != null && k.fKey.wasPressedThisFrame) break;
                if (k != null && k.eKey.wasPressedThisFrame && dua && !DuaOkunuyor) { duaKaynagi.clip = dua; duaKaynagi.volume = duaSesi; duaKaynagi.Play(); DuaOkunuyor = true; }
                yield return null;
            }

            // kalkma: dua sürüyorsa yumuşakça kısılır
            Oturuyor = false; gecis = true; o.arayuz.Gosterge(null); o.arayuz.IncelemeYazisi(null); if (hisirti) hisirtiKaynagi.PlayOneShot(hisirti, 0.4f); bool kesildi = DuaOkunuyor; DuaOkunuyor = false;
            Quaternion s0 = yuva.rotation; Vector3 sp = yuva.position, p2 = oturmaYeri.position + Vector3.up * goz0; Vector3 se = s0.eulerAngles; float egim = Mathf.DeltaAngle(0f, se.x);
            for (float t = 0f; t < kalkmaSuresi; t += Time.deltaTime) { yuva.position = Vector3.Lerp(sp, p2, Y(t / kalkmaSuresi)); if (kesildi) duaKaynagi.volume = duaSesi * (1f - Mathf.Clamp01(t / (kalkmaSuresi * 0.8f))); yield return null; }
            duaKaynagi.Stop(); o.oyuncu.Yerlestir(oturmaYeri.position, se.y, egim); yuva.localPosition = new Vector3(0f, goz0, 0f); o.enabled = true; o.KontroluAc(); gecis = false; kalkti?.Invoke();
        }
    }
}
