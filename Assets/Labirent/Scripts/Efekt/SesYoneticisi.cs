using System.Collections.Generic;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Bütün ses efektleri. Ses düzeyleri buradan ayarlanır.</summary>
    [DefaultExecutionOrder(-55)]
    public class SesYoneticisi : MonoBehaviour
    {
        public static SesYoneticisi Ornek { get; private set; }
        public AudioClip[] adimlar; public AudioClip carpma, onay, cicekAcilma, tasKapi, evKapisi;
        [Range(0, 1)] public float genel = 1, adimSesi = .3f, carpmaSesi = .5f, onaySesi = .6f, kapiSesi = .75f;
        /// <summary>Hangi ses kaç kez çaldı (otomatik test için).</summary>
        public readonly Dictionary<string, int> Calinan = new Dictionary<string, int>();
        AudioSource adimKaynagi, kaynak; int sonAdim = -1;

        void Awake() { Ornek = this; adimKaynagi = Kaynak(); kaynak = Kaynak(); }
        AudioSource Kaynak() { var k = gameObject.AddComponent<AudioSource>(); k.playOnAwake = false; k.spatialBlend = 0; return k; }
        void Cal(string ad, AudioClip c, float s) { if (!c) return; kaynak.PlayOneShot(c, s * genel); Say(ad); }
        void Say(string ad) { Calinan.TryGetValue(ad, out int n); Calinan[ad] = n + 1; }

        public void Adim()
        {
            int i = Random.Range(0, adimlar.Length - 1); if (i >= sonAdim && sonAdim >= 0) i++; sonAdim = i;   // aynı ses art arda gelmez
            adimKaynagi.pitch = Random.Range(.93f, 1.07f); adimKaynagi.PlayOneShot(adimlar[i], adimSesi * genel); Say("adim");
        }
        public void Carpma(float guc = 1) => Cal("carpma", carpma, carpmaSesi * guc);
        public void Onay() => Cal("onay", onay, onaySesi);
        public void CicekAcilma() => Cal("cicek", cicekAcilma, kapiSesi);
        public void TasKapi() => Cal("taskapi", tasKapi, kapiSesi);
        public void EvKapisi() => Cal("evkapisi", evKapisi, kapiSesi);
    }
}
