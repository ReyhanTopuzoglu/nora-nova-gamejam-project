using UnityEngine;

namespace NoraVN
{
    /// <summary>Müzik (yumuşak geçişli), ortam sesi ve efektler. Ses düzeyleri ayarlardan gelir.</summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] float fadeSeconds = 1.5f; SaveManager save;
        [Header("Müzik arkada kalır")]
        [SerializeField, Range(0, 1), Tooltip("Müziğin genel düzeyi (ayarlardaki müzik sesiyle çarpılır)")] float musicLevel = .32f;
        [SerializeField, Range(0, 1), Tooltip("Biri konuşurken müziğin kalan payı")] float underVoice = .35f;
        [SerializeField, Range(0, 1), Tooltip("Efekt ya da ortam sesi varken müziğin kalan payı")] float underSound = .6f;
        [SerializeField, Tooltip("Konuşma bitince müziğin geri açılmadan beklediği süre (cümle aralarında inip çıkmasın)")] float duckHold = 1.2f;
        float duck = 1, holdUntil;
        class Channel
        {
            public AudioSource a, b; public AudioClip clip; public float volume;
            public void Play(AudioClip c) { if (c == clip) return; clip = c; (a, b) = (b, a); a.clip = c; a.volume = 0; if (c) a.Play(); else a.Stop(); }
            public void Step(float d)
            {
                a.volume = Mathf.MoveTowards(a.volume, clip ? volume : 0, d); b.volume = Mathf.MoveTowards(b.volume, 0, d);
                if (b.isPlaying && b.volume <= 0) b.Stop();
            }
            /// <summary>Hazır sahne açılırken kısa sürede söner ve durur; sahne kapanınca kaldığı yerden, yumuşakça döner.</summary>
            public void Hush(float d) { a.volume = Mathf.MoveTowards(a.volume, 0, d); b.volume = Mathf.MoveTowards(b.volume, 0, d); if (a.volume <= 0 && a.isPlaying) a.Pause(); if (b.volume <= 0 && b.isPlaying) b.Stop(); }
            public void Wake() { if (clip && !a.isPlaying) { a.UnPause(); if (!a.isPlaying) a.Play(); } }
            public void Silence() { a.volume = b.volume = 0; }
        }
        Channel music, ambience; AudioSource effects, voice; bool muted, voiceHeld; float ambienceLevel = 1;
        public AudioClip Ambience => ambience.clip;

        void Awake() { save = GetComponent<SaveManager>(); music = Make(); ambience = Make(); effects = Source(false); voice = Source(false); save.SettingsChanged += Refresh; }
        void Start() => Refresh();
        void OnDestroy() { if (save) save.SettingsChanged -= Refresh; }
        Channel Make() => new Channel { a = Source(true), b = Source(true) };
        AudioSource Source(bool loop) { var s = gameObject.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0; return s; }
        void Refresh() { var s = save.Settings; AudioListener.volume = s.master; music.volume = s.music * musicLevel * duck; ambience.volume = s.effects * .6f * ambienceLevel; effects.volume = s.effects; voice.volume = s.voice; }
        void Update()
        {
            if (muted) { music.Hush(Time.unscaledDeltaTime / .8f); ambience.Silence(); return; }
            Duck(); music.Wake();
            float d = Time.unscaledDeltaTime / Mathf.Max(.05f, fadeSeconds); music.Step(d); ambience.Step(d);
        }
        /// <summary>Konuşma, efekt ya da ortam sesi varken müzik geri çekilir: çabuk iner, ağır ağır geri gelir.</summary>
        void Duck()
        {
            bool talk = voice.isPlaying || voiceHeld; if (talk || effects.isPlaying) holdUntil = Time.unscaledTime + duckHold;
            float hedef = talk ? underVoice : effects.isPlaying || ambience.clip ? underSound : 1; if (hedef > duck && Time.unscaledTime < holdUntil) hedef = duck;
            duck = Mathf.MoveTowards(duck, hedef, Time.unscaledDeltaTime / (hedef < duck ? .5f : 2.5f)); music.volume = save.Settings.music * musicLevel * duck;
        }
        /// <summary>Çalan müzik ve o anki düzeyi (testler okur).</summary>
        public AudioClip Music => music.clip; public float MusicVolume => music.a.isPlaying ? music.a.volume : 0;
        public void PlayMusic(AudioClip clip) { queued = false; music.Play(clip); }
        /// <summary>Hazır sahneden ya da videodan sonra çalacak müzik: o bitene kadar bekler, eskisi yarıda karışmaz.</summary>
        public void QueueMusic(AudioClip clip) { queued = true; next = clip; }
        public void FlushMusic() { if (queued) PlayMusic(next); }
        bool queued; AudioClip next;
        public void PlayAmbience(AudioClip clip, float level = 1) { ambienceLevel = level; ambience.volume = save.Settings.effects * .6f * level; ambience.Play(clip); }
        public void PlayEffect(AudioClip clip) { if (clip) effects.PlayOneShot(clip); }
        /// <summary>Bir seslendirme başladı (testler dinler).</summary>
        public event System.Action<AudioClip> VoiceStarted;
        public bool VoicePlaying => voice.isPlaying; public AudioClip Voice => voice.clip; public float VoiceTime => voice.time;
        /// <summary>Önceki konuşmayı keser, yenisini başlatır. Aynı anda tek ses konuşur.</summary>
        public void PlayVoice(AudioClip clip) { StopVoice(); if (!clip) return; voice.clip = clip; voice.Play(); VoiceStarted?.Invoke(clip); }
        public void StopVoice() { voiceHeld = false; voice.Stop(); voice.clip = null; }
        /// <summary>Menü ya da büyüteç açıkken konuşma bekler, kapanınca kaldığı yerden sürer.</summary>
        public void HoldVoice(bool hold) { if (hold == voiceHeld) return; voiceHeld = hold; if (hold) voice.Pause(); else voice.UnPause(); }
        /// <summary>Kendi sesi olan hazır sahneler oynarken hikâyenin müziğini susturur.</summary>
        public void SetMuted(bool value) { muted = value; if (!value) FlushMusic(); }
    }
}
