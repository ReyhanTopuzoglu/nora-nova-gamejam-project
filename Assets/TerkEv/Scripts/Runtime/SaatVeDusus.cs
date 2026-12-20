using System.Collections;
using Nora.YananEv;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Nora.TerkEv
{
    /// <summary>
    /// Çatı katında yerde duran cep saati. Alınınca göz önüne gelir, Nora'nın iki cümlesi geçer, tahtalar gıcırdar ve kırılır, boşluğa düşülür.
    /// Olay sırası ve sesler görsel romandaki düşüş sahnesinin aynısıdır. Çarpınca "Bitti" olayı çalışır ve "Sonraki Sahne" açılır (boşsa yalnız olay çalışır).
    /// </summary>
    public class SaatVeDusus : Etkilesimli
    {
        [Header("Saat")] public Transform saat; public GameObject golge; public float uzaklik = 0.42f; public Vector3 durus = new Vector3(-64f, 0f, 0f); public Light incelemeIsigi; public float isikGucu = 0.3f; public Volume incelemeGoruntusu;
        [TextArea] public string[] sozler; public float sozSuresi = 2.9f;
        [Header("Kırılma")] [Tooltip("Oyuncunun üstünde duracağı nokta (zemin)")] public Transform kirilmaNoktasi; [Tooltip("Tahtaların altındaki karanlık kuyu; yalnızca kırılınca görünür")] public GameObject bosluk; public Collider zemin; public Rigidbody[] tahtalar; public ParticleSystem toz;
        [Header("Düşüş")] public float dususSuresi = 1.2f; public float enFazlaHiz = 15f; [Range(0, 2)] public float sarsinti = 1f; public ParticleSystem hizCizgileri; public Light dipIsigi; public float dipGucu = 60f; public YanginAtmosfer atmosfer; public Color boslukRengi = new Color(0.035f, 0.02f, 0.06f);
        [Header("Ses")] public AudioSource efekt, ruzgar; public AudioClip alma, gicirti, kirilma, carpma; public MuzikKutusu muzik;
        [Header("Sonrası")] public string sonrakiSahne = "IkinciEvrenTanitim"; public UnityEvent bitti;

        public enum Asama { Yerde, Elde, Gicirdiyor, Dusuyor, Carpti }
        public Asama Simdi { get; private set; }
        public float DusulenYol { get; private set; }
        public override string Ipucu => "Saati al";
        public override bool Etkin => base.Etkin && Simdi == Asama.Yerde;

        OyuncuEtkilesimi kim; Transform kam, yuva; float travma;
        void Awake() { if (dipIsigi) dipIsigi.enabled = false; }
        public override void Etkiles(OyuncuEtkilesimi o) { kim = o; kam = o.kamera.transform; yuva = kam.parent; Simdi = Asama.Elde; o.KontroluKapat(); StartCoroutine(Oyna()); }

        static float S(float t) => Mathf.SmoothStep(0f, 1f, t);
        void Sars()
        {
            travma = Mathf.Max(0f, travma - Time.deltaTime * 0.7f); float q = sarsinti * travma * travma, f = Time.time * 21f; float N(float a) => Mathf.PerlinNoise(a, f) * 2f - 1f;
            kam.SetLocalPositionAndRotation(new Vector3(N(1.3f), N(5.7f), 0f) * (0.13f * q), Quaternion.Euler(new Vector3(N(9.1f), N(13.9f), N(17.3f)) * (5f * q)));
        }
        void Hava(float a) { if (incelemeIsigi) { incelemeIsigi.enabled = a > 0.001f; incelemeIsigi.intensity = isikGucu * a; } if (incelemeGoruntusu) incelemeGoruntusu.weight = a; }

        IEnumerator Oyna()
        {
            // --- saat yerden göze kalkar; oyuncu çatlak tahtaların üstüne doğru bir adım atar
            efekt.PlayOneShot(alma, 0.7f); if (golge) golge.SetActive(false); foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 y0 = yuva.position, s0 = saat.position; Quaternion q0 = yuva.rotation, r0 = saat.rotation, cevir = Quaternion.identity; float boy = y0.y - kirilmaNoktasi.position.y, yon = yuva.eulerAngles.y; Vector3 y1 = kirilmaNoktasi.position + Vector3.up * boy;
            Vector3 ks = kam.localPosition; Quaternion kr = kam.localRotation; float sure = 1.3f + sozler.Length * sozSuresi; int soz = 0;
            for (float t = 0f; t < sure; t += Time.deltaTime)
            {
                float a = S(t / 1.2f); yuva.SetPositionAndRotation(Vector3.Lerp(y0, y1, S(t / 2.2f)), Quaternion.Slerp(q0, Quaternion.Euler(10f, yon, 0f), a)); kam.SetLocalPositionAndRotation(Vector3.Lerp(ks, Vector3.zero, a), Quaternion.Slerp(kr, Quaternion.identity, a));
                if (Mouse.current != null && a > 0.9f) { Vector2 d = Vector2.ClampMagnitude(Mouse.current.delta.ReadValue(), 120f) * 0.2f; cevir = Quaternion.AngleAxis(-d.x, Vector3.up) * Quaternion.AngleAxis(d.y, Vector3.right) * cevir; }
                Eldeki(s0, r0, a, cevir); Hava(a); if (soz < sozler.Length && t > 1.1f + soz * sozSuresi) kim.arayuz.Mesaj(sozler[soz++], sozSuresi - 0.35f); yield return null;
            }

            // --- gıcırtı: tahtalar esner, bakış aşağı kayar
            Simdi = Asama.Gicirdiyor; efekt.PlayOneShot(gicirti, 0.9f); travma = 0.55f; var tp = new Vector3[tahtalar.Length]; for (int i = 0; i < tp.Length; i++) tp[i] = tahtalar[i].transform.localPosition;
            for (float t = 0f; t < 1.05f; t += Time.deltaTime)
            {
                Sars(); float a = S(t / 0.8f); yuva.rotation = Quaternion.Euler(Mathf.Lerp(10f, 46f, a), yon, 0f); yuva.position = y1 + Vector3.down * (0.035f * a); Eldeki(s0, r0, 1f, cevir); saat.position += Vector3.down * 0.1f * a + kam.right * 0.1f * a; Hava(1f - a);
                for (int i = 0; i < tp.Length; i++) tahtalar[i].transform.localPosition = tp[i] + Vector3.down * (0.03f * a * Mathf.PerlinNoise(i * 3.1f, t * 9f)); yield return null;
            }
            Hava(0f);

            // --- kırılma: tahtalar kopar, zemin kalkar
            Simdi = Asama.Dusuyor; efekt.PlayOneShot(kirilma); travma = 1.25f; if (zemin) zemin.enabled = false; if (bosluk) bosluk.SetActive(true); Baslat(toz); saat.SetParent(null, true);
            foreach (var t in tahtalar) { t.gameObject.SetActive(true); t.isKinematic = false; t.useGravity = true; Vector3 d = t.transform.position - kirilmaNoktasi.position; d.y = 0; t.linearVelocity = d * Random.Range(0.4f, 1.1f) + Vector3.down * Random.Range(0.2f, 1.6f); t.angularVelocity = Random.insideUnitSphere * 3.4f; }
            for (float t = 0f; t < 0.22f; t += Time.deltaTime) { Sars(); Perde(new Color(1f, 0.9f, 0.72f), 0.3f * Mathf.Exp(-t * 12f)); yield return null; }

            // --- düşüş: yukarıda küçülen çatı katı, aşağıdan yükselen lavanta ışık
            ruzgar.Play(); if (dipIsigi) dipIsigi.enabled = true; Baslat(hizCizgileri); kim.kamera.farClipPlane = 70f; float hiz = 0f, m0 = muzik ? muzik.ezgi.volume : 0f; Vector3 b0 = yuva.position, sr = saat.position - b0; Color zem = kim.kamera.backgroundColor, du = atmosfer ? atmosfer.dumanRengi : default, isi = atmosfer ? atmosfer.isiRengi : default;
            for (float t = 0f; t < dususSuresi; t += Time.deltaTime)
            {
                float u = t / dususSuresi; hiz = Mathf.Min(enFazlaHiz, hiz + 20f * Time.deltaTime); DusulenYol += hiz * Time.deltaTime; travma = Mathf.Max(travma, 0.34f + 0.2f * u); Sars();
                float egim = Mathf.Lerp(46f, -76f, S(t / 0.5f)); yuva.SetPositionAndRotation(b0 + Vector3.down * DusulenYol, Quaternion.Euler(egim, yon + 40f * u, Mathf.Sin(t * 2.3f) * 7f));
                Vector3 yan = yuva.right * (0.34f * Mathf.Sin(t * 1.5f + 0.6f)) + yuva.up * (0.16f * Mathf.Sin(t * 2.1f)) + yuva.forward * 0.95f; saat.position = yuva.position + Vector3.Lerp(sr, yan, S(t / 0.4f)); saat.Rotate(new Vector3(70f, 150f, 40f) * Time.deltaTime, Space.World);
                if (hizCizgileri) hizCizgileri.transform.position = yuva.position + Vector3.down * 7f; if (dipIsigi) { dipIsigi.transform.position = yuva.position + Vector3.down * Mathf.Lerp(7f, 2.2f, u); dipIsigi.intensity = dipGucu * u * u; }
                kim.kamera.backgroundColor = Color.Lerp(zem, boslukRengi, u * 3f); if (incelemeIsigi) { incelemeIsigi.enabled = true; incelemeIsigi.intensity = isikGucu * 1.3f * S(t / 0.4f); } if (atmosfer) { atmosfer.dumanRengi = Color.Lerp(du, boslukRengi, u); atmosfer.isiRengi = Color.Lerp(isi, boslukRengi, u); } if (muzik) muzik.ezgi.volume = m0 * (1f - Mathf.Clamp01(t / 0.9f)); Perde(Color.white, 0f); yield return null;
            }

            // --- çarpma: lavanta parlama, kararma
            Simdi = Asama.Carpti; ruzgar.Stop(); if (muzik) muzik.ezgi.Stop(); efekt.PlayOneShot(carpma); travma = 1.35f; if (hizCizgileri) hizCizgileri.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (float t = 0f; t < 1.7f; t += Time.deltaTime) { Sars(); float p = Mathf.Exp(-t * 3.2f), k = S((t - 0.02f) / 0.35f); Perde(Color.Lerp(Color.black, new Color(0.88f, 0.8f, 1f), p), Mathf.Max(0.85f * p, k)); yield return null; }
            Perde(Color.black, 1f); bitti?.Invoke(); if (string.IsNullOrEmpty(sonrakiSahne)) yield break;
            if (Application.CanStreamedLevelBeLoaded(sonrakiSahne)) SceneManager.LoadScene(sonrakiSahne); else Debug.LogError($"[TerkEv] '{sonrakiSahne}' sahnesi Build Settings'te yok.");
        }
        void Eldeki(Vector3 s0, Quaternion r0, float a, Quaternion cevir)
        {
            Vector3 goz = kam.position + kam.forward * uzaklik + kam.up * (0.012f + 0.006f * Mathf.Sin(Time.time * 1.7f)); Quaternion q = kam.rotation * cevir * Quaternion.Euler(durus.x, durus.y, durus.z + 3f * Mathf.Sin(Time.time * 1.1f)); saat.SetPositionAndRotation(Vector3.Lerp(s0, goz, a), Quaternion.Slerp(r0, q, a));
        }
        static void Baslat(ParticleSystem p) { if (!p) return; p.gameObject.SetActive(true); p.Play(); }
        void Perde(Color c, float a) { kim.arayuz.perde.color = c; kim.arayuz.Perde(a); }
    }
}
