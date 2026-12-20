using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>
    /// Hastane penceresi sahnesinin sesleri. BirdSequence'in saatini ve pozlarını yalnızca OKUR; kuşa, görsellere,
    /// kameraya hiçbir şey yazmaz. Bileşen kapatılır ya da sessize alınırsa sahne aynen çalışır.
    ///  • Oda: sürekli havalandırma uğultusu + uzaktan yumuşak monitör bipi (döngü).
    ///  • Hastane: arada bir uzaktan ayak sesi, kapı, servis arabası, anons zili.
    ///  • Kuş (camın arkasından): her kanat vuruşunda kanat sesi (kanadın gerçek hareketinden bulunur),
    ///    konarken ayak, kanat kapanırken tüy hışırtısı, gagalarken minik tık, çok seyrek kısık ötüş.
    /// Tüm zamanlama sekans saatine bağlıdır: aynı sahne her oynatmada aynı anlarda aynı sesleri verir.
    /// </summary>
    [DisallowMultipleComponent]
    public class HospitalBirdAudio : MonoBehaviour
    {
        public enum Group { Wing, Foot, Peck, Call, Hospital }

        [Serializable]
        public struct Cue
        {
            public float time; public string clip; public float gain, pan, pitch; public Group group;
            public override string ToString() =>
                string.Format(System.Globalization.CultureInfo.InvariantCulture, "SND\t{0:0.000}\t{1}\t{2:0.000}\t{3:0.000}\t{4:0.000}\t{5}", time, clip, gain, pan, pitch, group);
        }

        [Header("Kaynaklar")]
        public BirdSequence sequence;
        public AudioClip roomTone, monitorLoop;
        public AudioClip[] wingFlaps, pecks, birdCalls, hospitalEvents;
        public AudioClip wingFold, landTap;

        [Header("Kontrol")]
        [Tooltip("SESLER AÇIK/KAPALI. Kapalıyken sesler yumuşakça susar; sahne aynen çalışır.")]
        public bool soundEnabled = true;
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float roomVolume = 0.35f;
        [Range(0f, 1f)] public float monitorVolume = 0.07f;
        [Range(0f, 1f)] public float hospitalVolume = 0.22f;
        [Range(0f, 1f)] public float wingVolume = 0.3f;
        [Range(0f, 1f)] public float footVolume = 0.35f;
        [Range(0f, 1f)] public float peckVolume = 0.22f;
        [Tooltip("Kuş ötüşü bilerek çok kısık ve seyrek.")]
        [Range(0f, 1f)] public float callVolume = 0.12f;

        [Header("Zamanlama")]
        [Tooltip("Kuş ötüşleri: konmadan sonraki saniyeler (çok az olsun diye yalnızca iki tane).")]
        public float[] callsAfterLanding = { 2.6f, 13.5f };
        [Tooltip("Uzak hastane seslerinin aralığı (saniye).")]
        public Vector2 hospitalInterval = new Vector2(7f, 13f);
        public float firstHospitalEvent = 3.0f;
        public int seed = 3;
        [Range(4, 16)] public int poolSize = 8;
        [Tooltip("Saat bundan fazla atlarsa (scrub) atlanan sesler çalınmaz.")]
        public float maxLateness = 0.25f;

        readonly List<Cue> schedule = new List<Cue>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource room, monitor;
        float lastTime = -1f, enabledFade = 1f, hospitalUntil;
        int next;
        System.Random hospRng;

        // ------------------------------------------------------------------ zamanlama (oynatmadan da hesaplanabilir)
        public List<Cue> BuildSchedule(float until)
        {
            var list = new List<Cue>();
            if (!sequence) return list;
            var flight = sequence.steps.Find(s => s is BirdFlightStep);
            var land = sequence.steps.Find(s => s is BirdLandingStep) as BirdLandingStep;
            var fold = sequence.steps.Find(s => s is BirdWingFoldStep);
            var forage = sequence.steps.Find(s => s is BirdForageStep) as BirdForageStep;
            float landed = sequence.LandedAt;

            // 1) kanat vuruşları: uçuş + konma boyunca kanat açısının tepe noktası = aşağı vuruşun başı
            if (flight && land)
            {
                float t0 = sequence.StartOf(flight), t1 = landed, dt = 1f / 240f;
                float a0 = sequence.PoseAt(t0).wingAngle, a1 = sequence.PoseAt(t0 + dt).wingAngle;
                int k = 0;
                for (float t = t0 + 2 * dt; t <= t1; t += dt)
                {
                    var p = sequence.PoseAt(t);
                    float a2 = p.wingAngle;
                    if (a1 > a0 && a1 >= a2 && p.wingOpen > 0.5f)
                    {
                        // vuruşun genliği ve kuşun kadraja yakınlığı sesi belirler
                        float near = Mathf.Clamp01((t - t0) / 1.6f);
                        float braking = sequence.Current is BirdLandingStep ? 1.1f : 1f;
                        list.Add(new Cue { time = t - dt, clip = Pick(wingFlaps, k), gain = Mathf.Lerp(0.25f, 1f, near * near) * braking,
                                           pan = Pan(p.position.x), pitch = 0.96f + 0.08f * Hash(k, 1), group = Group.Wing });
                        k++;
                    }
                    a0 = a1; a1 = a2;
                }
            }
            // 2) konma: ayaklar mermere değiyor
            if (landed >= 0) list.Add(new Cue { time = landed, clip = Name(landTap), gain = 1f, pan = Pan(sequence.PoseAt(landed).position.x), pitch = 1f, group = Group.Foot });
            // 3) kanat kapanırken tüyler yerine oturuyor
            if (fold) list.Add(new Cue { time = sequence.StartOf(fold) + 0.05f, clip = Name(wingFold), gain = 0.8f, pan = Pan(sequence.PoseAt(landed).position.x), pitch = 1f, group = Group.Wing });
            // 4) gagalama: gaganın mermere değdiği anlar
            if (forage)
            {
                float fs = sequence.StartOf(forage);
                for (int i = 0; i < forage.PeckCount; i++)
                {
                    float ct = fs + forage.ContactTime(i);
                    list.Add(new Cue { time = ct, clip = Pick(pecks, i), gain = 0.8f + 0.2f * Hash(i, 7), pan = Pan(sequence.PoseAt(ct).position.x) + 0.05f, pitch = 0.94f + 0.12f * Hash(i, 9), group = Group.Peck });
                }
            }
            // 5) kuş ötüşü: çok az
            if (landed >= 0)
                for (int i = 0; i < callsAfterLanding.Length; i++)
                    list.Add(new Cue { time = landed + callsAfterLanding[i], clip = Pick(birdCalls, i), gain = i == 0 ? 0.8f : 1f, pan = Pan(sequence.PoseAt(landed).position.x), pitch = 1f, group = Group.Call });
            // 6) uzak hastane sesleri
            var rng = new System.Random(seed); float h = firstHospitalEvent; int j = 0;
            while (h < until)
            {
                list.Add(new Cue { time = h, clip = Pick(hospitalEvents, j), gain = 0.7f + 0.3f * (float)rng.NextDouble(), pan = (float)rng.NextDouble() * 1.2f - 0.6f, pitch = 0.97f + 0.06f * (float)rng.NextDouble(), group = Group.Hospital });
                h += Mathf.Lerp(hospitalInterval.x, hospitalInterval.y, (float)rng.NextDouble()); j++;
            }
            list.Sort((x, y) => x.time.CompareTo(y.time));
            return list;
        }

        static float Hash(int i, int s) { uint x = (uint)(i * 374761393 + s * 668265263); x = (x ^ (x >> 13)) * 1274126177u; return (x & 0xFFFF) / 65535f; }
        static float Pan(float worldX) => Mathf.Clamp(worldX / 9.6f, -1f, 1f) * 0.6f;
        static string Name(AudioClip c) => c ? c.name : "";
        static string Pick(AudioClip[] a, int i) => a != null && a.Length > 0 && a[i % a.Length] ? a[i % a.Length].name : "";

        public float GroupVolume(Group g) => g switch
        {
            Group.Wing => wingVolume, Group.Foot => footVolume, Group.Peck => peckVolume, Group.Call => callVolume, _ => hospitalVolume
        };

        // ------------------------------------------------------------------ oynatma
        void Awake()
        {
            foreach (var c in Collect()) if (c && !clips.ContainsKey(c.name)) clips.Add(c.name, c);
            room = Loop("Room", roomTone); monitor = Loop("Monitor", monitorLoop);
            for (int i = 0; i < poolSize; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f; voices.Add(s);
            }
        }

        IEnumerable<AudioClip> Collect()
        {
            foreach (var a in new[] { wingFlaps, pecks, birdCalls, hospitalEvents }) if (a != null) foreach (var c in a) yield return c;
            yield return wingFold; yield return landTap;
        }

        AudioSource Loop(string n, AudioClip c)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
            if (c) s.Play();
            return s;
        }

        void Update()
        {
            enabledFade = Mathf.MoveTowards(enabledFade, soundEnabled ? 1f : 0f, Time.unscaledDeltaTime / 0.6f);
            float m = masterVolume * enabledFade;
            if (room) room.volume = roomVolume * m;
            if (monitor) monitor.volume = monitorVolume * m;
            if (enabledFade <= 0f) foreach (var v in voices) if (v.isPlaying) v.Stop();
            if (!sequence) return;

            float now = sequence.Time;
            if (now < 0f) return;
            bool restarted = now < lastTime;
            if (restarted || schedule.Count == 0 || now > hospitalUntil - 5f)
            {
                hospitalUntil = now + 120f;
                schedule.Clear(); schedule.AddRange(BuildSchedule(hospitalUntil));
                sequence.PoseAt(now);   // sekansın iç durumunu bu karenin zamanına geri getir
                float from = (lastTime < 0f || restarted) ? now - 1e-4f : lastTime;
                next = 0; while (next < schedule.Count && schedule[next].time <= from) next++;
            }
            while (next < schedule.Count && schedule[next].time <= now)
            {
                var c = schedule[next++];
                if (now - c.time <= maxLateness && soundEnabled) Play(c, m);
            }
            lastTime = now;
        }

        void Play(Cue c, float m)
        {
            if (string.IsNullOrEmpty(c.clip) || !clips.TryGetValue(c.clip, out var clip)) return;
            AudioSource v = null;
            foreach (var s in voices) if (!s.isPlaying) { v = s; break; }
            if (!v) v = voices[0];
            v.clip = clip; v.pitch = c.pitch; v.panStereo = c.pan; v.volume = c.gain * GroupVolume(c.group) * m;
            v.Play();
        }
    }
}
