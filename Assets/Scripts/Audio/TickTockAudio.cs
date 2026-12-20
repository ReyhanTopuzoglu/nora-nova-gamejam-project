using UnityEngine;
using UnityEngine.Audio;

namespace PocketWatch
{
    /// <summary>
    /// Tik-tak sesini çalar. Zamanlama rastgele değildir: ClockHands.Ticked olayına bağlıdır,
    /// yani yelkovan her tik çizgisini geçtiğinde bir ses çalar (tik, tak, tik, tak...).
    /// Ses dosyası atanmamışsa sistem sessizce bekler ve bir kez uyarı verir; Inspector'dan klip atanabilir.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class TickTockAudio : MonoBehaviour
    {
        [SerializeField] ClockHands clockHands;

        [Header("Clips (Assets/Audio/SFX)")]
        [SerializeField] AudioClip tickClip;
        [Tooltip("Boşsa tik sesi daha düşük perdeyle tak olarak kullanılır.")]
        [SerializeField] AudioClip tockClip;
        [SerializeField, Range(0.5f, 1.5f)] float tockPitchWhenReusingTick = 0.86f;

        [Header("Mixing")]
        [Tooltip("Audio Mixer'daki SFX grubu.")]
        [SerializeField] AudioMixerGroup outputGroup;
        [SerializeField, Range(0f, 1f)] float volume = 0.55f;

        [Header("Emphasis (saat incelenirken)")]
        [SerializeField, Range(1f, 2.5f)] float emphasisMultiplier = 1.6f;
        [SerializeField, Min(0.01f)] float emphasisFadeSeconds = 0.4f;

        AudioSource source;
        float emphasis01;
        float emphasisTarget;
        bool warnedMissingClip;

        public float Volume { get => volume; set => volume = Mathf.Clamp01(value); }

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            if (outputGroup) source.outputAudioMixerGroup = outputGroup;
        }

        void OnEnable()
        {
            if (clockHands) clockHands.Ticked += OnTicked;
        }

        void OnDisable()
        {
            if (clockHands) clockHands.Ticked -= OnTicked;
        }

        void Update()
        {
            emphasis01 = Mathf.MoveTowards(emphasis01, emphasisTarget, Time.unscaledDeltaTime / emphasisFadeSeconds);
        }

        public void SetEmphasis(bool on) => emphasisTarget = on ? 1f : 0f;

        void OnTicked(int index)
        {
            bool isTick = (index & 1) == 0;
            AudioClip clip = isTick ? tickClip : (tockClip ? tockClip : tickClip);

            if (!clip)
            {
                if (!warnedMissingClip)
                {
                    Debug.LogWarning($"[{nameof(TickTockAudio)}] Tik/Tak ses klibi atanmadı. Inspector'dan Assets/Audio/SFX içindeki bir klibi atayın.", this);
                    warnedMissingClip = true;
                }
                return;
            }

            source.pitch = (!isTick && !tockClip) ? tockPitchWhenReusingTick : 1f;
            float scale = volume * Mathf.Lerp(1f, emphasisMultiplier, emphasis01);
            source.PlayOneShot(clip, scale);
        }
    }
}
