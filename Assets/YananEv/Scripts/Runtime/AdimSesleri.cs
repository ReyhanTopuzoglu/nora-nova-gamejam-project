using UnityEngine;

namespace Nora.YananEv
{
    /// <summary>Kamera salınımının adım anlarında ahşap zemin sesleri çalar; aynı ses arka arkaya gelmez.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AdimSesleri : MonoBehaviour
    {
        public OyuncuKamera kamera; public OyuncuKontrol oyuncu; public AudioClip[] adimlar;
        [Range(0f, 1f)] public float yurumeSesi = 0.22f; [Range(0f, 1f)] public float kosmaSesi = 0.36f;
        AudioSource kaynak; int son = -1;
        void Awake() => kaynak = GetComponent<AudioSource>();
        void OnEnable() { if (kamera) kamera.Adim += Cal; }
        void OnDisable() { if (kamera) kamera.Adim -= Cal; }
        void Cal()
        {
            if (adimlar == null || adimlar.Length == 0) return;
            int i = Random.Range(0, adimlar.Length); if (i == son) i = (i + 1) % adimlar.Length; son = i;
            kaynak.pitch = Random.Range(0.93f, 1.07f); kaynak.PlayOneShot(adimlar[i], oyuncu.Kosuyor ? kosmaSesi : yurumeSesi);
        }
    }
}
