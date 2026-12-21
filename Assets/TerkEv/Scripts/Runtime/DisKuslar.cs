using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Dışarıdaki kuşlar: sahne açılırken açık havadaki gibidir, eve girince duvarın ardından gelir gibi boğulur. Çatı katında düşüş başlayınca söner.</summary>
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public class DisKuslar : MonoBehaviour
    {
        [Tooltip("Boğulmanın süresi (sn)")] public float sure = 3f; public float acikKesim = 16000f, bogukKesim = 2000f; [Range(0f, 1f)] public float acikSes = 0.45f, bogukSes = 0.5f;
        public SaatVeDusus dusus;
        /// <summary>0 açık hava, 1 boğuk (testler okur).</summary>
        public float Bogukluk { get; private set; }
        AudioSource s; AudioLowPassFilter f; float son = 1f;
        void Awake() { s = GetComponent<AudioSource>(); f = GetComponent<AudioLowPassFilter>(); Uygula(); }
        void Update()
        {
            Bogukluk = Mathf.MoveTowards(Bogukluk, 1f, Time.deltaTime / sure);
            if (dusus && dusus.Simdi >= SaatVeDusus.Asama.Dusuyor) son = Mathf.MoveTowards(son, 0f, Time.deltaTime / 0.5f);
            Uygula();
        }
        void Uygula() { float a = Mathf.SmoothStep(0f, 1f, Bogukluk); f.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(acikKesim), Mathf.Log(bogukKesim), a)); s.volume = Mathf.Lerp(acikSes, bogukSes, a) * son; }
    }
}
