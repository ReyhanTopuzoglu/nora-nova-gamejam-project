using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Nora.Letter.Audio
{
    /// <summary>
    /// Mektup sahnesinin sesleri. LetterSequence'in açılış saatini ve adımların durumunu her karede yalnızca OKUR;
    /// animasyonlara, görsellere veya kameraya hiçbir şey yazmaz. Bileşen kapatılırsa ya da sessize alınırsa sahne
    /// aynen çalışmaya devam eder.
    ///  • Cue'lar: bir animasyon adımının başlangıcına göre zamanlanmış tek seferlik sesler (mühür, kâğıt...).
    ///  • Kalem: InkTextReveal'in harf ilerlemesine göre kelime kelime çizgi sesi, noktalamada dokunuş.
    ///  • Pikseller: PixelGlyphText'te havalanan kare sayısı arttıkça seyrek kristal çınlamaları.
    /// </summary>
    [DisallowMultipleComponent]
    public class LetterAudioDirector : MonoBehaviour
    {
        public enum OffsetMode { Fixed, SealSeparate, UnfoldBottom }

        [Serializable]
        public class SoundCue
        {
            public string label;
            [Tooltip("Sesin bağlı olduğu animasyon adımı (LetterSequence açılış listesinde olmalı).")]
            public LetterStep step;
            public OffsetMode offsetMode = OffsetMode.Fixed;
            [Tooltip("Adımın başlangıcına (veya seçilen ana) eklenen saniye.")]
            public float offset;
            public string soundId;
            [Tooltip("Birden çok vuruş (ör. düşen parçalar).")]
            [Min(1)] public int count = 1;
            [Tooltip("Vuruşların yayıldığı süre (saniye).")]
            public float spread;
            [Range(0f, 1.5f)] public float volume = 1f;
            [Tooltip("Kapalıysa sahne yeniden oynatıldığında bu ses tekrar çalmaz.")]
            public bool replayOnRestart = true;
            [NonSerialized] public bool firedOnce;
        }

        public struct PlayedSound
        {
            public float openingTime;
            public string soundId;
            public string clip;
            public LetterSoundGroup group;
            public float gain, pan, pitch;
        }

        [Header("Kaynaklar")]
        public LetterSequence sequence;
        public LetterAudioProfile profile;
        public InkTextReveal ink;
        public PixelGlyphText pixelText;

        [Header("Kontrol")]
        [Tooltip("SESLER AÇIK/KAPALI. Kapalıyken hiçbir ses çalmaz, çalanlar yumuşakça susar; sahne aynen çalışır.")]
        public bool soundEnabled = true;
        [Tooltip("Oyun sırasında bu tuş sesleri açıp kapatır (None = kapalı).")]
        public KeyCode toggleKey = KeyCode.M;
        [Tooltip("Açık/kapalı tercihini PlayerPrefs'te saklar (oyun yeniden açılınca hatırlanır).")]
        public bool rememberToggle = false;
        const string PrefKey = "Nora.Letter.SoundEnabled";
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float sealVolume = 1f;
        [Range(0f, 1f)] public float paperVolume = 1f;
        [Range(0f, 1f)] public float penVolume = 1f;
        [Range(0f, 1f)] public float pixelVolume = 1f;
        [Tooltip("Ses havuzundaki toplam kanal sayısı.")]
        [Range(4, 24)] public int poolSize = 12;
        [Tooltip("Saat bundan daha fazla atlarsa (ör. önizleme/scrub), atlanan sesler çalınmaz.")]
        public float maxLateness = 0.25f;

        [Header("Zamanlanmış sesler")]
        public List<SoundCue> cues = new List<SoundCue>();

        [Header("Kalem")]
        public string penStrokeId = "Pen_Stroke";
        public string penTapId = "Pen_Tap";
        [Tooltip("Çizgi sesinin 'yazan' kısmı (klibin bu oranı bitince kelime sürüyorsa yeni çizgi başlar).")]
        [Range(0.3f, 1f)] public float penStrokeUse = 0.6f;
        [Tooltip("Bir karede bundan fazla harf atlanırsa (scrub) kalem sesi çalmaz.")]
        public int penMaxJump = 8;

        [Header("Pikseller")]
        public string pixelChimeId = "Pixel_Chime";
        public string pixelDriftId = "Pixel_Drift";
        [Tooltip("Bir çınlama için gereken yeni havalanan kare sayısı.")]
        public int cellsPerChime = 10;
        public Vector2 chimeInterval = new Vector2(0.35f, 0.9f);
        public Vector2 driftInterval = new Vector2(3f, 6f);
        [Tooltip("Bu kadar saniye sonra çınlamalar seyrekleşip sakin bir düzeye iner.")]
        public float pixelCalmAfter = 8f;
        [Tooltip("Sakin düzeyde aralıkların çarpanı.")]
        public float pixelCalmFactor = 1.8f;

        [Header("Kayıt (test ve önizleme için)")]
        public bool recordLog;

        public event Action<PlayedSound> Played;
        public readonly List<PlayedSound> Log = new List<PlayedSound>();

        // ---------------------------------------------------------------- çalışma durumu
        class Voice
        {
            public AudioSource src;
            public LetterSoundGroup group;
            public float baseGain;
            public float soften = 1f, softenTarget = 1f;
            public float duck = 1f;
            public float stopFade = 1f;
            public bool stopping;
            public float endTime;
            public float startTime;
            public bool Alive(float now) => now < endTime && stopFade > 0f;
        }

        readonly List<Voice> voices = new List<Voice>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, int> lastClip = new Dictionary<string, int>();
        System.Random rnd = new System.Random(1234);
        float prevOpening = -1f;
        bool muted;

        // kalem
        int penHead = -1;
        bool penInWord;
        int penWordEnd;
        float penStrokeUntil;
        float prevInk;

        // pikseller
        int prevFloating;
        float chimeAccum;
        float nextChimeAt, nextDriftAt;
        float pixelStartTime = -1f;
        int lastChimeIndex = -1;

        public bool Muted { get => muted; set { muted = value; ApplyVolumes(0f); } }
        public float Now => Time.time;
        public int ActiveVoices { get { int n = 0; float t = Now; foreach (var v in voices) if (v.Alive(t)) n++; return n; } }

        public int ActiveVoicesIn(LetterSoundGroup g)
        {
            int n = 0; float t = Now;
            foreach (var v in voices) if (v.group == g && v.Alive(t) && !v.stopping) n++;
            return n;
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake()
        {
            if (!sequence) sequence = FindAnyObjectByType<LetterSequence>();
            if (!ink) ink = FindAnyObjectByType<InkTextReveal>(FindObjectsInactive.Include);
            if (!pixelText) pixelText = FindAnyObjectByType<PixelGlyphText>();
            BuildPool();
        }

        void Start()
        {
            if (rememberToggle && PlayerPrefs.HasKey(PrefKey)) soundEnabled = PlayerPrefs.GetInt(PrefKey) == 1;
        }

        void OnDisable() { StopAll(0.04f); }

        /// <summary>Sesleri açar/kapatır. Kapatınca çalan sesler 40 ms içinde susar.</summary>
        public void SetSoundEnabled(bool on)
        {
            soundEnabled = on;
            if (!on) StopAll(0.04f);
            if (rememberToggle) { PlayerPrefs.SetInt(PrefKey, on ? 1 : 0); PlayerPrefs.Save(); }
        }

        public void ToggleSound() => SetSoundEnabled(!soundEnabled);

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

        void OnDestroy()
        {
            foreach (var v in voices) if (v.src) Destroy(v.src.gameObject);
            voices.Clear();
        }

        void BuildPool()
        {
            if (voices.Count > 0) return;
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Voice " + i) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f; src.dopplerLevel = 0f;
                voices.Add(new Voice { src = src, endTime = -1f });
            }
        }

        bool wasEnabled = true;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (wasEnabled && !soundEnabled) StopAll(0.04f);   // Inspector'dan kapatıldıysa da sus
            wasEnabled = soundEnabled;
            if (!sequence) { ApplyVolumes(dt); return; }

            float now = sequence.OpeningTime;
            if (now < 0f || now + 0.001f < prevOpening)
            {
                if (prevOpening >= 0f) RestartState();
                prevOpening = now;
                ApplyVolumes(dt);
                return;
            }

            if (soundEnabled)
            {
                FireCues(prevOpening, now);
                UpdatePen(now);
                UpdatePixels(now);
            }
            prevOpening = now;
            ApplyVolumes(dt);
        }

        void RestartState()
        {
            StopAll(0.08f);
            foreach (var c in cues) if (c != null && c.replayOnRestart) c.firedOnce = false;
            penHead = -1; penInWord = false; prevInk = 0f;
            prevFloating = 0; chimeAccum = 0f; pixelStartTime = -1f;
        }

        // ---------------------------------------------------------------- cue'lar
        float CueStart(LetterStep step)
        {
            if (!sequence || !step) return float.NaN;
            foreach (var c in sequence.opening) if (c != null && c.step == step) return c.start;
            return float.NaN;
        }

        /// <summary>Cue'nun açılış saatindeki ilk vuruş anı.</summary>
        public float CueTime(SoundCue cue)
        {
            float s = CueStart(cue.step);
            if (float.IsNaN(s)) return float.NaN;
            switch (cue.offsetMode)
            {
                case OffsetMode.SealSeparate:
                    if (cue.step is WaxSealBreak w) s += w.separateAt;
                    break;
                case OffsetMode.UnfoldBottom:
                    if (cue.step is ParchmentUnfold u) s += u.bottomStart * u.Duration;
                    break;
            }
            return s + cue.offset;
        }

        void FireCues(float from, float to)
        {
            foreach (var cue in cues)
            {
                if (cue == null || cue.firedOnce && !cue.replayOnRestart) continue;
                float t0 = CueTime(cue);
                if (float.IsNaN(t0)) continue;
                int n = Mathf.Max(1, cue.count);
                for (int k = 0; k < n; k++)
                {
                    float tk = t0 + (n > 1 ? cue.spread * k / (n - 1) + Jitter(cue, k) : 0f);
                    // from: önceki karenin saati (açılıştan önce -1), to: bu karenin saati
                    if (!(from < tk && tk <= to) || to - tk > maxLateness) continue;
                    Play(cue.soundId, cue.volume, to);
                }
                if (to >= t0 + cue.spread) cue.firedOnce = true;
            }
        }

        float Jitter(SoundCue cue, int k)
        {
            // deterministik küçük sapma: düşen parçalar makine gibi eşit aralıklı olmasın
            float h = Mathf.Abs(Mathf.Sin((k + 1) * 12.9898f + cue.soundId.Length * 78.233f) * 43758.5453f) % 1f;
            return (h - 0.5f) * Mathf.Min(0.08f, cue.spread / Mathf.Max(1, cue.count));
        }

        // ---------------------------------------------------------------- kalem
        void UpdatePen(float now)
        {
            if (!ink) return;
            float p = ink.CurrentProgress;
            var tmp = ink.GetComponent<TMP_Text>();
            if (!tmp || p <= 0f || p >= 1f && prevInk >= 1f) { prevInk = p; if (p <= 0f) { penHead = -1; penInWord = false; } return; }
            var info = tmp.textInfo;
            int n = info != null ? info.characterCount : 0;
            if (n == 0) { prevInk = p; return; }

            int head = Mathf.Min(n - 1, Mathf.FloorToInt(p * (n + ink.softness)));
            if (head - penHead > penMaxJump && penHead >= 0) { penHead = head; prevInk = p; return; }

            for (int i = penHead + 1; i <= head; i++)
            {
                char c = info.characterInfo[i].character;
                if (char.IsWhiteSpace(c)) { penInWord = false; continue; }
                if (char.IsPunctuation(c))
                {
                    penInWord = false;
                    if (c == '.' || c == ',' || c == ';' || c == ':' || c == '!' || c == '?' || c == '…')
                        Play(penTapId, 1f, now);
                    continue;
                }
                if (!penInWord)
                {
                    penInWord = true;
                    penWordEnd = i;
                    while (penWordEnd + 1 < n && char.IsLetterOrDigit(info.characterInfo[penWordEnd + 1].character)) penWordEnd++;
                    StartStroke(now, penWordEnd - i + 1, p);
                }
                else if (Now >= penStrokeUntil && penWordEnd - i >= 2)
                {
                    StartStroke(now, penWordEnd - i + 1, p);
                }
            }
            penHead = Mathf.Max(penHead, head);
            prevInk = p;
        }

        void StartStroke(float now, int letters, float p)
        {
            // harf/saniye: son karedeki ilerleme hızından
            float rate = 30f;
            if (ink && Time.deltaTime > 0f)
            {
                var tmp = ink.GetComponent<TMP_Text>();
                int n = tmp ? tmp.textInfo.characterCount : 60;
                float d = (p - prevInk) * (n + ink.softness) / Time.deltaTime;
                if (d > 1f) rate = Mathf.Clamp(d, 6f, 80f);
            }
            float wordSeconds = letters / rate;
            var snd = profile ? profile.Find(penStrokeId) : null;
            int clipIndex = -1;
            if (snd != null && snd.clips.Length > 0)
            {
                // kelime süresine en yakın 4 çizgiden rastgele biri, son çalınan hariç
                var order = new List<int>();
                for (int i = 0; i < snd.clips.Length; i++) if (snd.clips[i]) order.Add(i);
                order.Sort((a, b) => Mathf.Abs(snd.clips[a].length * penStrokeUse - wordSeconds)
                                    .CompareTo(Mathf.Abs(snd.clips[b].length * penStrokeUse - wordSeconds)));
                int take = Mathf.Min(4, order.Count);
                lastClip.TryGetValue(penStrokeId, out int last);
                var pick = new List<int>();
                for (int i = 0; i < take; i++) if (order[i] != last || take == 1) pick.Add(order[i]);
                if (pick.Count > 0) clipIndex = pick[rnd.Next(pick.Count)];
            }
            float len = Play(penStrokeId, 1f, now, clipIndex);
            penStrokeUntil = Now + Mathf.Max(0.06f, len * penStrokeUse);
        }

        // ---------------------------------------------------------------- pikseller
        void UpdatePixels(float now)
        {
            if (!pixelText || pixelText.Reveal <= 0.05f) { prevFloating = pixelText ? pixelText.LastFloatingCells : 0; return; }
            if (pixelStartTime < 0f)
            {
                pixelStartTime = Now;
                nextChimeAt = Now + 0.4f;
                nextDriftAt = Now + 0.8f;
            }
            int floating = pixelText.LastFloatingCells;
            int delta = floating - prevFloating;
            if (delta > 0) chimeAccum += delta;
            prevFloating = floating;

            float calm = Mathf.Lerp(1f, pixelCalmFactor, Mathf.Clamp01((Now - pixelStartTime) / Mathf.Max(0.01f, pixelCalmAfter)));
            if (chimeAccum >= cellsPerChime && Now >= nextChimeAt)
            {
                chimeAccum = 0f;
                var snd = profile ? profile.Find(pixelChimeId) : null;
                int idx = -1;
                if (snd != null && snd.clips.Length > 1)
                {
                    // komşu notaya yakın, ama aynı nota değil: melodik ve dağınık olmayan dizi
                    int step = rnd.Next(1, 3) * (rnd.Next(2) == 0 ? -1 : 1);
                    idx = lastChimeIndex < 0 ? rnd.Next(snd.clips.Length) : (lastChimeIndex + step + snd.clips.Length) % snd.clips.Length;
                    lastChimeIndex = idx;
                }
                Play(pixelChimeId, Mathf.Lerp(0.6f, 1f, (float)rnd.NextDouble()), now, idx);
                nextChimeAt = Now + Lerp(chimeInterval) * calm;
            }
            if (floating > 0 && Now >= nextDriftAt)
            {
                Play(pixelDriftId, 1f, now);
                nextDriftAt = Now + Lerp(driftInterval) * calm;
            }
        }

        float Lerp(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)rnd.NextDouble());

        // ---------------------------------------------------------------- çalma
        float GroupVolume(LetterSoundGroup g)
        {
            float user = g == LetterSoundGroup.Seal ? sealVolume : g == LetterSoundGroup.Paper ? paperVolume
                       : g == LetterSoundGroup.Pen ? penVolume : pixelVolume;
            var gs = profile ? profile.Group(g) : null;
            return user * (gs != null ? gs.volume : 1f);
        }

        /// <summary>Bir sesi adıyla çalar. Döndürdüğü değer klibin süresidir (çalmadıysa 0).</summary>
        public float Play(string soundId, float volume = 1f) => Play(soundId, volume, sequence ? sequence.OpeningTime : 0f);

        float Play(string soundId, float volume, float openingTime, int forcedClip = -1)
        {
            if (!soundEnabled || !profile || string.IsNullOrEmpty(soundId)) return 0f;
            var snd = profile.Find(soundId);
            if (snd == null || snd.clips == null || snd.clips.Length == 0) return 0f;
            float t = Now;
            if (lastPlayed.TryGetValue(soundId, out float lp) && t - lp < snd.cooldown) return 0f;

            int ci = forcedClip;
            if (ci < 0 || ci >= snd.clips.Length)
            {
                lastClip.TryGetValue(soundId, out int last);
                ci = rnd.Next(snd.clips.Length);
                if (snd.clips.Length > 1 && ci == last && lastPlayed.ContainsKey(soundId)) ci = (ci + 1 + rnd.Next(snd.clips.Length - 1)) % snd.clips.Length;
            }
            var clip = snd.clips[ci];
            if (!clip) return 0f;
            lastClip[soundId] = ci;
            lastPlayed[soundId] = t;

            BuildPool();
            var gs = profile.Group(snd.group);
            int maxV = gs != null ? gs.maxVoices : 4;
            // grup sınırı: en eskiyi yumuşakça kıs
            while (ActiveVoicesIn(snd.group) >= maxV)
            {
                Voice oldest = null;
                foreach (var v in voices) if (v.group == snd.group && v.Alive(t) && !v.stopping && (oldest == null || v.startTime < oldest.startTime)) oldest = v;
                if (oldest == null) break;
                oldest.stopping = true;
            }
            if (snd.softenOthersTo < 1f)
                foreach (var v in voices) if (v.group == snd.group && v.Alive(t)) v.softenTarget = Mathf.Min(v.softenTarget, snd.softenOthersTo);

            var voice = FreeVoice(t);
            float pitch = Mathf.Lerp(snd.pitch.x, snd.pitch.y, (float)rnd.NextDouble());
            float gain = Mathf.Max(0f, snd.volume * volume * (1f + ((float)rnd.NextDouble() * 2f - 1f) * snd.volumeJitter));
            float pan = ((float)rnd.NextDouble() * 2f - 1f) * snd.panSpread;

            voice.group = snd.group; voice.baseGain = gain; voice.soften = voice.softenTarget = 1f;
            voice.stopFade = 1f; voice.stopping = false; voice.startTime = t;
            voice.endTime = t + clip.length / Mathf.Max(0.01f, pitch) + 0.05f;
            voice.duck = DuckFor(snd.group, t);
            var src = voice.src;
            src.Stop();
            src.clip = clip; src.pitch = pitch; src.panStereo = pan;
            src.volume = VoiceVolume(voice);
            src.mute = muted;
            src.Play();

            var ev = new PlayedSound { openingTime = openingTime, soundId = soundId, clip = clip.name, group = snd.group, gain = gain * GroupVolume(snd.group), pan = pan, pitch = pitch };
            if (recordLog) Log.Add(ev);
            Played?.Invoke(ev);
            return clip.length / Mathf.Max(0.01f, pitch);
        }

        Voice FreeVoice(float t)
        {
            Voice best = null;
            foreach (var v in voices) if (!v.Alive(t)) return v;
            // havuz dolu: en düşük öncelikli gruptaki (Pixel > Pen > Paper > Seal) en eski ses
            foreach (var v in voices)
                if (best == null || (int)v.group > (int)best.group || v.group == best.group && v.startTime < best.startTime) best = v;
            return best;
        }

        float DuckFor(LetterSoundGroup g, float t)
        {
            var gs = profile ? profile.Group(g) : null;
            if (gs == null || gs.duckedBy == null || gs.duckedBy.Count == 0 || gs.duckLevel >= 1f) return 1f;
            foreach (var other in gs.duckedBy) if (ActiveVoicesIn(other) > 0) return gs.duckLevel;
            return 1f;
        }

        float VoiceVolume(Voice v) =>
            (muted ? 0f : 1f) * masterVolume * (profile ? profile.masterVolume : 1f) * GroupVolume(v.group) * v.baseGain * v.soften * v.duck * v.stopFade;

        void ApplyVolumes(float dt)
        {
            float t = Now;
            foreach (var v in voices)
            {
                if (!v.src) continue;
                v.src.mute = muted;
                if (!v.Alive(t)) { if (v.src.isPlaying) v.src.Stop(); v.src.volume = 0f; continue; }
                if (v.stopping) v.stopFade = Mathf.MoveTowards(v.stopFade, 0f, dt / 0.04f);
                v.soften = Mathf.MoveTowards(v.soften, v.softenTarget, dt / 0.3f);
                float duckTarget = DuckFor(v.group, t);
                v.duck = Mathf.MoveTowards(v.duck, duckTarget, dt / 0.25f);
                v.src.mute = muted;
                v.src.volume = VoiceVolume(v);
                if (v.stopFade <= 0f) { v.src.Stop(); v.endTime = -1f; }
            }
        }

        // ---------------------------------------------------------------- kontrol API'si
        /// <summary>Bütün sesleri kısa bir sönümle durdurur.</summary>
        public void StopAll(float fade = 0.04f)
        {
            foreach (var v in voices)
            {
                if (v.src == null) continue;
                if (fade <= 0f || !isActiveAndEnabled) { v.src.Stop(); v.endTime = -1f; }
                else v.stopping = true;
            }
        }

        public void SetGroupVolume(LetterSoundGroup g, float volume)
        {
            volume = Mathf.Clamp01(volume);
            switch (g)
            {
                case LetterSoundGroup.Seal: sealVolume = volume; break;
                case LetterSoundGroup.Paper: paperVolume = volume; break;
                case LetterSoundGroup.Pen: penVolume = volume; break;
                default: pixelVolume = volume; break;
            }
        }

        /// <summary>Bir grubun cue seslerini (zamanlamasıyla) yeniden çalar; Inspector menüsünden dinlemek için.</summary>
        public void PlayGroup(LetterSoundGroup g)
        {
            if (!Application.isPlaying) return;
            StopAll();
            float first = float.MaxValue;
            foreach (var c in cues) { var s = profile ? profile.Find(c.soundId) : null; if (s != null && s.group == g) first = Mathf.Min(first, CueTime(c)); }
            if (first == float.MaxValue) { Play(g == LetterSoundGroup.Pen ? penStrokeId : pixelChimeId); return; }
            foreach (var c in cues)
            {
                var s = profile ? profile.Find(c.soundId) : null;
                if (s == null || s.group != g) continue;
                int n = Mathf.Max(1, c.count);
                for (int k = 0; k < n; k++)
                {
                    float d = CueTime(c) - first + (n > 1 ? c.spread * k / (n - 1) : 0f);
                    StartCoroutine(PlayLater(c.soundId, c.volume, d));
                }
            }
        }

        System.Collections.IEnumerator PlayLater(string id, float vol, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            lastPlayed.Remove(id);
            Play(id, vol);
        }

        [ContextMenu("Dinle: Mühür")] void AuditionSeal() => PlayGroup(LetterSoundGroup.Seal);
        [ContextMenu("Dinle: Parşömen")] void AuditionPaper() => PlayGroup(LetterSoundGroup.Paper);
        [ContextMenu("Dinle: Kalem")] void AuditionPen() => PlayGroup(LetterSoundGroup.Pen);
        [ContextMenu("Dinle: Pikseller")] void AuditionPixel() => PlayGroup(LetterSoundGroup.Pixel);
        [ContextMenu("Tüm sesleri durdur")] void ContextStop() => StopAll();
        [ContextMenu("Sesleri aç / kapat")] void ContextToggle() => ToggleSound();
    }
}
