using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Nora.TerkEv
{
    /// <summary>
    /// Açılan kapının ardındaki eşik. Oyuncu geçince görüntü ikinci evrenin lavanta ışığına karışır ve sonraki sahne açılır.
    /// Lethe Gölü'ndeki BolumGecisi ile aynı düzen: "Sonraki Sahne" Build Settings'te olmalı; boşsa yalnız "Bolum Bitti" olayı çalışır (görsel roman köprüsü buraya bağlanır).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EvCikisi : MonoBehaviour
    {
        public OyuncuEtkilesimi oyuncu; public string sonrakiSahne = "IkinciEvrenTanitim"; public UnityEvent bolumBitti;
        public Light esikIsigi; public float isikGucu = 5f; public ParticleSystem parilti; public AudioSource ses; public float kararma = 2.4f, ilerleme = 0.7f;
        public bool Basladi { get; private set; }
        public bool Bitti { get; private set; }
        bool isik;

        void Awake() { if (esikIsigi) { esikIsigi.intensity = 0f; esikIsigi.enabled = false; } }
        /// <summary>Kapi.aciliyor olayına bağlı: kapının ardındaki ışık yavaşça gelir.</summary>
        public void IsigiAc() { isik = true; if (esikIsigi) esikIsigi.enabled = true; if (parilti) parilti.Play(); }
        void Update() { if (isik && esikIsigi) esikIsigi.intensity = Mathf.MoveTowards(esikIsigi.intensity, isikGucu, Time.deltaTime * isikGucu / 2.2f); }
        void OnTriggerEnter(Collider c) { if (!Basladi && c.transform == oyuncu.oyuncu.transform) StartCoroutine(Gec()); }

        IEnumerator Gec()
        {
            Basladi = true; oyuncu.KontroluKapat(); if (ses) ses.Play(); var yuva = oyuncu.kamera.transform.parent; Vector3 a = yuva.position, b = a + transform.forward * ilerleme;
            for (float t = 0f; t < kararma; t += Time.deltaTime) { float u = t / kararma; yuva.position = Vector3.Lerp(a, b, u * (2f - u)); oyuncu.arayuz.Perde(Mathf.SmoothStep(0f, 1f, u)); yield return null; }
            oyuncu.arayuz.Perde(1f); yield return new WaitForSeconds(0.4f);
            Bitti = true; bolumBitti?.Invoke(); if (string.IsNullOrEmpty(sonrakiSahne)) yield break;
            if (Application.CanStreamedLevelBeLoaded(sonrakiSahne)) SceneManager.LoadScene(sonrakiSahne); else Debug.LogError($"[TerkEv] '{sonrakiSahne}' sahnesi Build Settings'te yok.");
        }
    }
}
