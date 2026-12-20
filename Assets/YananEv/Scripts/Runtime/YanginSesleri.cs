using System.Collections;
using UnityEngine;

namespace Nora.YananEv
{
    /// <summary>Sürekli ateş yatağı, rüzgâr ve uğultu; aralıklı çıtırdama, kiriş gıcırtısı ve düşen küçük parçalar.
    /// Kiriş düşerken Kis() ortamı kısa süre geriye çeker, böylece çarpma sesi öne çıkar.</summary>
    public class YanginSesleri : MonoBehaviour
    {
        [Header("Sürekli (kaynak sesi temel düzeydir)")] public AudioSource[] surekli;
        [Header("Aralıklı")] public AudioSource[] noktalar;
        public AudioClip[] citirtilar, gicirtilar, dokuntuler;
        public Vector2 citirtiAralik = new Vector2(1.2f, 3.8f), gicirtiAralik = new Vector2(9f, 17f), dokuntuAralik = new Vector2(5f, 11f);
        [Range(0f, 1f)] public float citirtiSesi = 0.4f, gicirtiSesi = 0.32f, dokuntuSesi = 0.45f;
        float[] temel; float kisma = 1f, hedef = 1f, donusHizi = 1f;
        public float Kisma => kisma;
        public int CalinanAraSes { get; private set; }

        void Awake() { temel = new float[surekli.Length]; for (int i = 0; i < temel.Length; i++) temel[i] = surekli[i].volume; }
        void OnEnable() { StartCoroutine(Dongu(citirtilar, citirtiAralik, () => citirtiSesi)); StartCoroutine(Dongu(gicirtilar, gicirtiAralik, () => gicirtiSesi)); StartCoroutine(Dongu(dokuntuler, dokuntuAralik, () => dokuntuSesi)); }

        IEnumerator Dongu(AudioClip[] k, Vector2 ara, System.Func<float> ses)
        {
            int son = -1;
            while (k != null && k.Length > 0 && noktalar.Length > 0)
            {
                yield return new WaitForSeconds(Random.Range(ara.x, ara.y));
                if (kisma < 0.95f) continue;                                   // kiriş olayı sırasında araya girme
                int i = Random.Range(0, k.Length); if (i == son) i = (i + 1) % k.Length; son = i;
                var s = noktalar[Random.Range(0, noktalar.Length)]; s.pitch = Random.Range(0.92f, 1.06f); s.PlayOneShot(k[i], ses() * Random.Range(0.7f, 1f)); CalinanAraSes++;
            }
        }
        public void Kis(float oran, float sure) { StopCoroutine(nameof(KisYap)); StartCoroutine(nameof(KisYap), new Vector2(oran, sure)); }
        IEnumerator KisYap(Vector2 v) { hedef = v.x; donusHizi = 6f; yield return new WaitForSeconds(v.y); hedef = 1f; donusHizi = 0.35f; }
        void Update() { kisma = Mathf.MoveTowards(kisma, hedef, donusHizi * Time.deltaTime); for (int i = 0; i < surekli.Length; i++) surekli[i].volume = temel[i] * kisma; }
    }
}
