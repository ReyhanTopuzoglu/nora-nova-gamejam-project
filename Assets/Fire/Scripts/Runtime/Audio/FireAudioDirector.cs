using System;
using System.Collections.Generic;
using Nora.Letter;
using UnityEngine;
using UnityEngine.Audio;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Nora.Fire.Audio
{
    /// <summary>
    /// HouseFire sahnesinin sesleri (LetterAudioDirector ile aynı yaklaşım). LetterSequence saatini ve alevlerin
    /// şiddetini yalnızca OKUR; görsellere, animasyonlara ve kameraya hiçbir şey yazmaz. Kapatılırsa sahne aynen çalışır.
    ///  • Ana yangın: uzunlukları farklı iki kusursuz döngü; seviye yanan alevlerin toplam şiddetini izler.
    ///  • Cam: yalnızca başlangıçta, yangının ilk adımına bağlı bir iki kırılma; tekrarlanmaz.
    ///  • Küçük patlama ve çıtırtı (popsEnabled, şu an kapalı): rastgele ama alt sınırı olan aralıklar; yangın büyüdükçe hafifçe sıklaşır.
    ///  • Ahşap: bir yangın adımına bağlı olaylar; kırılma → gecikme → ağır düşüş → küçük enkaz.
    /// </summary>
    [DisallowMultipleComponent]
    public class FireAudioDirector : MonoBehaviour
    {
        [Serializable]
        public class WoodEvent
        {
            public string label;
            [Tooltip("Olayın bağlı olduğu yangın adımı (LetterSequence listesinde olmalı).")] public LetterStep step;
            [Tooltip("Adım başladıktan kaç saniye sonra kırılma sesi başlar.")] public float offset = 3f;
            [Tooltip("Kırılma sesinin başından ağır düşüşe kadar geçen süre.")] public float fallDelay = 1.5f;
            [Tooltip("Düşüşten küçük parçalara kadar geçen süre.")] public float debrisDelay = 0.3f;
            [Tooltip("Hangi ses çeşidi (0, 1, 2): küçükten büyüğe.")] public int variant;
            [Range(-1f, 1f)] public float pan;
            [Range(0f, 1.5f)] public float volume = 1f;
        }

        [Serializable]
        public class GlassEvent
        {
            public string label;
            [Tooltip("Olayın bağlı olduğu yangın adımı.")] public LetterStep step;
            [Tooltip("Adımın başlangıcına göre saniye (eksi: yangından önce).")] public float offset;
            public int variant;
            [Range(-1f, 1f)] public float pan;
            [Range(0f, 1.5f)] public float volume = 1f;
        }

        public struct PlayedSound { public float time; public string soundId, clip; public FireSoundGroup group; public float gain, pan, pitch, length; }

        [Header("Kaynaklar")]
        public LetterSequence sequence;
        public FireAudioProfile profile;
        [Tooltip("MainMixer'daki SFX grubu (saat sesleriyle aynı).")] public AudioMixerGroup outputGroup;

        [Header("Kontrol")]
        [Tooltip("SESLER AÇIK/KAPALI. Kapalıyken çalanlar yumuşakça susar; sahne aynen çalışır.")]
        public bool soundEnabled = true;
        [Tooltip("Oyun sırasında bu tuş sesleri açıp kapatır (None = kapalı).")] public KeyCode toggleKey = KeyCode.M;
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Tooltip("Ana yangın sesi")] [Range(0f, 1f)] public float ambienceVolume = 1f;
        [Tooltip("Küçük patlama ve çıtırtılar")] [Range(0f, 1f)] public float popsVolume = 1f;
        [Tooltip("Ahşap kırılma ve düşme")] [Range(0f, 1f)] public float woodVolume = 1f;
        [Tooltip("Cam kırılması (yalnızca başlangıç)")] [Range(0f, 1f)] public float glassVolume = 1f;

        [Header("Cam kırılması")]
        public string glassId = "Glass_Break";
        public List<GlassEvent> glassEvents = new List<GlassEvent>();

        [Header("Küçük patlama ve çıtırtı")]
        [Tooltip("Kapalıyken küçük patlama ve çıtırdama sesleri hiç gelmez.")] public bool popsEnabled = false;
        public string popId = "Fire_Pop";
        public string snapId = "Fire_Snap";
        [Range(0f, 1f), Tooltip("Patlama gelme olasılığı; kalanı çıtırdama.")] public float popChance = 0.45f;
        [Tooltip("Yangın küçükken iki ses arası süre (en az, en çok).")] public Vector2 intervalCalm = new Vector2(3.2f, 6f);
        [Tooltip("Yangın en büyükken iki ses arası süre (en az, en çok).")] public Vector2 intervalFull = new Vector2(2.2f, 4.4f);
        [Tooltip("Ahşap olayından önce ve sonra bırakılan boşluk (saniye).")] public Vector2 woodClearance = new Vector2(1.2f, 1.2f);

        [Header("Ahşap olayları")]
        public string crackId = "Beam_Crack";
        public string fallId = "Beam_Fall";
        public string debrisId = "Beam_Debris";
        public List<WoodEvent> woodEvents = new List<WoodEvent>();
        [Tooltip("Saat bundan fazla atlarsa (önizleme/scrub) atlanan sesler çalınmaz.")] public float maxLateness = 0.25f;

        public event Action<PlayedSound> Played;

        class Voice { public AudioSource src; public FireSoundGroup group; public float gain, duck = 1f, end = -1f; }

        const int PoolSize = 6;
        readonly List<Voice> voices = new List<Voice>();
        readonly List<AudioSource> loopSources = new List<AudioSource>();
        readonly Dictionary<string, int> lastClip = new Dictionary<string, int>();
        readonly System.Random rnd = new System.Random();
        FlameLine[] flames = new FlameLine[0];
        float maxIntensity, prevTime = -1f, nextPop = -1f, enabledFade = 1f, loopDuck = 1f;

        /// <summary>Yangının büyüklüğü (0..1): yanan alevlerin toplam şiddeti.</summary>
        public float Intensity { get; private set; }
        public IReadOnlyList<AudioSource> LoopSources => loopSources;
        public int ActiveVoices(FireSoundGroup? g = null)
        {
            int n = 0; foreach (var v in voices) if (v.end > Time.time && (g == null || v.group == g)) n++; return n;
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake()
        {
            if (!sequence) sequence = FindAnyObjectByType<LetterSequence>();
            flames = FindObjectsByType<FlameLine>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var f in flames) maxIntensity += f.intensity;
            for (int i = 0; i < PoolSize; i++) voices.Add(new Voice { src = NewSource("Voice " + i, false) });
            if (!profile) return;
            foreach (var l in profile.loops) { var s = NewSource("Loop " + l.id, true); s.clip = l.clip; loopSources.Add(s); }
        }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f; s.outputAudioMixerGroup = outputGroup;
            return s;
        }

        void OnDisable()
        {
            foreach (var v in voices) { if (v.src) v.src.Stop(); v.end = -1f; }
            foreach (var s in loopSources) if (s) s.Stop();
            enabledFade = 0f;
        }

        public void ToggleSound() => soundEnabled = !soundEnabled;

        void Update()
        {
            if (toggleKey == KeyCode.None) return;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && Enum.TryParse(toggleKey.ToString(), out Key key) && key != Key.None && kb[key].wasPressedThisFrame) ToggleSound();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(toggleKey)) ToggleSound();
#endif
        }

        // Adımlar LetterSequence.Update'te işlendikten sonra okunur.
        void LateUpdate()
        {
            if (!sequence || !profile) return;
            float now = sequence.ArrivalTime;
            float sum = 0f; foreach (var f in flames) if (f) sum += f.CurrentIntensity;
            Intensity = maxIntensity > 0f ? Mathf.Clamp01(sum / maxIntensity) : 0f;
            enabledFade = Mathf.MoveTowards(enabledFade, soundEnabled ? 1f : 0f, Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime) / 0.15f);

            if (now < prevTime - 0.001f)   // sahne baştan başladı
            {
                foreach (var v in voices) { v.src.Stop(); v.end = -1f; }
                prevTime = -1f; nextPop = -1f;
            }
            if (now >= 0f)
            {
                if (soundEnabled) { UpdateGlass(prevTime, now); UpdateWood(prevTime, now); if (popsEnabled) UpdatePops(now); else nextPop = -1f; }
                prevTime = now;
            }
            UpdateVolumes(Time.deltaTime);
        }

        // ---------------------------------------------------------------- ahşap
        /// <summary>Kırılma sesinin sahne saatindeki anı (adım listede yoksa NaN).</summary>
        public float WoodTime(WoodEvent e) => e == null ? float.NaN : StepTime(e.step, e.offset);
        public float GlassTime(GlassEvent e) => e == null ? float.NaN : StepTime(e.step, e.offset);

        float StepTime(LetterStep step, float offset)
        {
            if (sequence && step) foreach (var c in sequence.arrival) if (c != null && c.step == step) return c.start + offset;
            return float.NaN;
        }

        void UpdateGlass(float from, float to)
        {
            foreach (var e in glassEvents)
            {
                float t = GlassTime(e);
                if (!float.IsNaN(t) && Crossed(t, from, to)) Play(glassId, e.volume, e.pan, e.variant);
            }
        }

        void UpdateWood(float from, float to)
        {
            foreach (var e in woodEvents)
            {
                float t = WoodTime(e);
                if (float.IsNaN(t)) continue;
                if (Crossed(t, from, to)) Play(crackId, e.volume, e.pan, e.variant);
                t += e.fallDelay;
                if (Crossed(t, from, to)) Play(fallId, e.volume, e.pan, e.variant);
                t += e.debrisDelay;
                if (Crossed(t, from, to)) Play(debrisId, e.volume, e.pan, e.variant);
            }
        }

        bool Crossed(float t, float from, float to) => from < t && t <= to && to - t <= maxLateness;

        // ---------------------------------------------------------------- küçük patlama ve çıtırtı
        void UpdatePops(float now)
        {
            if (Intensity < 0.04f) { nextPop = -1f; return; }
            if (nextPop < 0f) nextPop = now + Interval() * 0.6f;
            if (now < nextPop) return;
            foreach (var e in woodEvents)       // ahşap olayına yer aç: ertele
            {
                float t = WoodTime(e), end = t + e.fallDelay + e.debrisDelay + woodClearance.y;
                if (now > t - woodClearance.x && now < end) { nextPop = end + (float)rnd.NextDouble() * 1.5f; return; }
            }
            Play(rnd.NextDouble() < popChance ? popId : snapId);
            nextPop = now + Interval();
        }

        float Interval()
        {
            var r = Vector2.Lerp(intervalCalm, intervalFull, Intensity);
            return Mathf.Lerp(r.x, r.y, (float)rnd.NextDouble());
        }

        // ---------------------------------------------------------------- çalma
        /// <summary>Bir sesi adıyla çalar. variant &lt; 0 ise rastgele seçilir. Grup sınırı doluysa çalmaz.</summary>
        public bool Play(string id, float volume = 1f, float pan = 0f, int variant = -1)
        {
            var snd = profile ? profile.Find(id) : null;
            if (!soundEnabled || snd == null || snd.clips.Length == 0) return false;
            var gs = profile.Group(snd.group);
            if (ActiveVoices(snd.group) >= (gs != null ? gs.maxVoices : 2)) return false;
            var v = voices.Find(x => x.end <= Time.time);
            if (v == null) return false;

            int n = snd.clips.Length, ci = variant >= 0 ? variant % n : rnd.Next(n);
            if (variant < 0 && n > 1 && lastClip.TryGetValue(id, out int last) && last == ci) ci = (ci + 1 + rnd.Next(n - 1)) % n;
            lastClip[id] = ci;
            var clip = snd.clips[ci];
            if (!clip) return false;

            float Rand() => (float)rnd.NextDouble() * 2f - 1f;
            float pitch = Mathf.Lerp(snd.pitch.x, snd.pitch.y, (float)rnd.NextDouble());
            v.group = snd.group; v.gain = snd.volume * volume * (1f + Rand() * snd.volumeJitter);
            v.duck = snd.group == FireSoundGroup.Pops && ActiveVoices(FireSoundGroup.Wood) > 0 && gs != null ? gs.duckLevel : 1f;
            v.end = Time.time + clip.length / pitch + 0.05f;
            v.src.clip = clip; v.src.pitch = pitch; v.src.panStereo = Mathf.Clamp(pan + Rand() * snd.panSpread, -1f, 1f);
            v.src.volume = Level(v.group) * v.gain * v.duck;
            v.src.Play();
            Played?.Invoke(new PlayedSound { time = sequence ? sequence.ArrivalTime : 0f, soundId = id, clip = clip.name, group = snd.group, gain = v.src.volume, pan = v.src.panStereo, pitch = pitch, length = clip.length / pitch });
            return true;
        }

        float Level(FireSoundGroup g)
        {
            float user = g == FireSoundGroup.Ambience ? ambienceVolume : g == FireSoundGroup.Pops ? popsVolume : g == FireSoundGroup.Glass ? glassVolume : woodVolume;
            var gs = profile.Group(g);
            return enabledFade * masterVolume * profile.masterVolume * user * (gs != null ? gs.volume : 1f);
        }

        float DuckTarget(FireSoundGroup g)
        {
            if (g == FireSoundGroup.Wood || ActiveVoices(FireSoundGroup.Wood) == 0) return 1f;
            var gs = profile.Group(g); return gs != null ? gs.duckLevel : 1f;
        }

        void UpdateVolumes(float dt)
        {
            foreach (var v in voices)
            {
                if (v.end <= Time.time) { v.src.volume = 0f; continue; }
                v.duck = Mathf.MoveTowards(v.duck, DuckTarget(v.group), dt / 0.25f);
                v.src.volume = Level(v.group) * v.gain * v.duck;
            }
            loopDuck = Mathf.MoveTowards(loopDuck, DuckTarget(FireSoundGroup.Ambience), dt / 0.35f);
            float grow = Mathf.Clamp01(Intensity / 0.08f);      // ilk alevle birlikte yumuşak giriş
            for (int i = 0; i < loopSources.Count && i < profile.loops.Count; i++)
            {
                var l = profile.loops[i]; var s = loopSources[i];
                if (!s.clip) continue;
                s.volume = Level(FireSoundGroup.Ambience) * l.volume * loopDuck * grow * Mathf.Lerp(l.byIntensity.x, l.byIntensity.y, Intensity);
                if (Intensity > 0f && !s.isPlaying) s.Play();
                else if (Intensity <= 0f && s.isPlaying) s.Stop();
            }
        }

        [ContextMenu("Dinle: Cam kırılması")] void AuditionGlass() => Play(glassId);
        [ContextMenu("Dinle: Küçük patlama")] void AuditionPop() => Play(popId);
        [ContextMenu("Dinle: Çıtırdama")] void AuditionSnap() => Play(snapId);
        [ContextMenu("Dinle: Ahşap kırılma")] void AuditionCrack() => Play(crackId);
        [ContextMenu("Dinle: Ahşap düşme")] void AuditionFall() => Play(fallId);
        [ContextMenu("Sesleri aç / kapat")] void ContextToggle() => ToggleSound();
    }
}
