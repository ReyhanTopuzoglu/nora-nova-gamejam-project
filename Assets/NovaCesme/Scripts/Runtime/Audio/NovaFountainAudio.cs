using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Nova Çeşmesi sesleri: sürekli, yumuşak su akışı (kesintisiz döngü), taşan akıntıdan ara sıra düşen damla,
    /// kitabede ışık belirirken çok hafif bir taş nefesi ve her harf belirirken yumuşak bir taş tınısı.
    /// Animasyonları yalnızca dinler; bu bileşen kapatılınca görüntüde hiçbir şey değişmez.
    /// </summary>
    public class NovaFountainAudio : MonoBehaviour
    {
        [Header("Bağlantılar")]
        public NovaInscription inscription;
        public NovaOverflowDrips overflow;

        [Header("Su")]
        public AudioClip waterLoop;
        [Range(0, 1)] public float waterVolume = 0.45f;
        [Tooltip("Açılışta suyun sessizlikten yükselme süresi (sn).")] public float waterFadeIn = 1.5f;
        public AudioClip[] drips;
        [Range(0, 1)] public float dripVolume = 0.3f;

        [Header("NOVA yazısı")]
        public AudioClip swell;
        [Range(0, 1)] public float swellVolume = 0.4f;
        public AudioClip[] letters;
        [Range(0, 1)] public float letterVolume = 0.5f;

        [Header("Genel")]
        [Range(0, 1)] public float master = 1f;

        AudioSource water, fx;
        float age;
        int dripIndex;

        /// <summary>Test için: son çalınan tek seferlik ses ve zamanı.</summary>
        public event System.Action<string, float> Played;

        void Awake()
        {
            water = gameObject.AddComponent<AudioSource>();
            water.clip = waterLoop; water.loop = true; water.playOnAwake = false; water.spatialBlend = 0f; water.volume = 0f;
            fx = gameObject.AddComponent<AudioSource>();
            fx.playOnAwake = false; fx.spatialBlend = 0f;
        }

        void OnEnable()
        {
            if (inscription) { inscription.GlowStarted += OnGlow; inscription.LetterStarted += OnLetter; }
            if (overflow) overflow.Landed += OnDrip;
        }

        void OnDisable()
        {
            if (inscription) { inscription.GlowStarted -= OnGlow; inscription.LetterStarted -= OnLetter; }
            if (overflow) overflow.Landed -= OnDrip;
        }

        void Start() { if (waterLoop) water.Play(); }

        void Update()
        {
            age += Time.deltaTime;
            water.volume = waterVolume * master * Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.01f, waterFadeIn));
        }

        void OnGlow() { Shot(swell, swellVolume, "ışık"); }

        void OnLetter(int i) { if (letters != null && letters.Length > 0) Shot(letters[Mathf.Clamp(i, 0, letters.Length - 1)], letterVolume, "harf " + "NOVA"[Mathf.Clamp(i, 0, 3)]); }

        void OnDrip()
        {
            if (drips == null || drips.Length == 0) return;
            Shot(drips[dripIndex++ % drips.Length], dripVolume * Random.Range(0.8f, 1f), "damla");
        }

        void Shot(AudioClip c, float v, string name)
        {
            if (!c) return;
            fx.PlayOneShot(c, v * master);
            Played?.Invoke(name, Time.time);
        }
    }
}
