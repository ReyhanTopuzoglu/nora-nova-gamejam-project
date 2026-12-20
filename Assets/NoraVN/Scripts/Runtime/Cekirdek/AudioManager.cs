using UnityEngine;

namespace NoraVN
{
    /// <summary>Müzik (yumuşak geçişli), ortam sesi ve efektler. Ses düzeyleri ayarlardan gelir.</summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] float fadeSeconds = 1.5f; SaveManager save;
        class Channel
        {
            public AudioSource a, b; public AudioClip clip; public float volume;
            public void Play(AudioClip c) { if (c == clip) return; clip = c; (a, b) = (b, a); a.clip = c; a.volume = 0; if (c) a.Play(); else a.Stop(); }
            public void Step(float d)
            {
                a.volume = Mathf.MoveTowards(a.volume, clip ? volume : 0, d); b.volume = Mathf.MoveTowards(b.volume, 0, d);
                if (b.isPlaying && b.volume <= 0) b.Stop();
            }
            public void Silence() { a.volume = b.volume = 0; }
        }
        Channel music, ambience; AudioSource effects; bool muted;
        public AudioClip Ambience => ambience.clip;

        void Awake() { save = GetComponent<SaveManager>(); music = Make(); ambience = Make(); effects = Source(false); save.SettingsChanged += Refresh; }
        void Start() => Refresh();
        void OnDestroy() { if (save) save.SettingsChanged -= Refresh; }
        Channel Make() => new Channel { a = Source(true), b = Source(true) };
        AudioSource Source(bool loop) { var s = gameObject.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0; return s; }
        void Refresh() { var s = save.Settings; AudioListener.volume = s.master; music.volume = s.music; ambience.volume = s.effects * .6f; effects.volume = s.effects; }
        void Update()
        {
            if (muted) { music.Silence(); ambience.Silence(); return; }
            float d = Time.unscaledDeltaTime / Mathf.Max(.05f, fadeSeconds); music.Step(d); ambience.Step(d);
        }
        public void PlayMusic(AudioClip clip) => music.Play(clip);
        public void PlayAmbience(AudioClip clip) => ambience.Play(clip);
        public void PlayEffect(AudioClip clip) { if (clip) effects.PlayOneShot(clip); }
        /// <summary>Kendi sesi olan hazır sahneler oynarken hikâyenin müziğini susturur.</summary>
        public void SetMuted(bool value) => muted = value;
    }
}
