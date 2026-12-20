using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace NoraHospitalBird
{
    /// <summary>
    /// Kuşun durumlarını sırayla oynatır: Uçuş → Konma → Kanat kapama → Yiyecek arama/gagalama → Bekleme.
    /// Her durum bir önceki durumun bitiş pozundan başlar, bu yüzden geçişler kesintisizdir.
    /// Son durum (bekleme) süresiz devam eder; ileride mektup sahnesi için yeni durumlar listeye eklenebilir
    /// (ör. kalkış) ya da başka bir sistem SetTime / Play ile akışı sürebilir.
    /// </summary>
    public class BirdSequence : MonoBehaviour
    {
        public BirdRig rig;
        public List<BirdStep> steps = new List<BirdStep>();
        public bool playOnStart = true;
        [Tooltip("Başlamadan önceki bekleme (saniye): kamera sabit sahneyi bir an gösterir.")]
        public float startDelay = 1.2f;

        [Header("Olaylar")]
        public UnityEvent onLanded = new UnityEvent();
        public UnityEvent onSettled = new UnityEvent();   // gagalama bitti, bekleme başladı

        float clock = -1f;
        bool landedRaised, settledRaised;
        readonly List<BirdPose> starts = new List<BirdPose>();

        public float Time => clock;
        public int CurrentIndex { get; private set; } = -1;
        public BirdStep Current => CurrentIndex >= 0 && CurrentIndex < steps.Count ? steps[CurrentIndex] : null;
        public float CurrentLocalTime { get; private set; }

        /// <summary>Konma anı (sekans saatine göre).</summary>
        public float LandedAt
        {
            get
            {
                float t = startDelay;
                foreach (var s in steps)
                {
                    if (s is BirdLandingStep l) return t + l.duration * l.touchdown;
                    t += s.duration;
                }
                return -1f;
            }
        }

        public float StartOf(BirdStep step)
        {
            float t = startDelay;
            foreach (var s in steps) { if (s == step) return t; t += s.duration; }
            return -1f;
        }

        void Start()
        {
            if (playOnStart) Play(); else SetTime(0f);
        }

        public void Play() { clock = 0f; landedRaised = settledRaised = false; Evaluate(clock); }

        public void SetTime(float t)
        {
            clock = t; landedRaised = t >= LandedAt; settledRaised = Current is BirdIdleStep;
            Evaluate(clock);
        }

        void Update()
        {
            if (clock < 0f) return;
            clock += UnityEngine.Time.deltaTime;
            Evaluate(clock);
            if (!landedRaised && LandedAt >= 0f && clock >= LandedAt) { landedRaised = true; onLanded?.Invoke(); }
            if (!settledRaised && Current is BirdIdleStep) { settledRaised = true; onSettled?.Invoke(); }
        }

        /// <summary>Verilen sekans zamanındaki pozu hesaplar ve iskelete uygular.</summary>
        public BirdPose Evaluate(float t)
        {
            var pose = PoseAt(t);
            if (rig) rig.Apply(pose);
            return pose;
        }

        public BirdPose PoseAt(float t)
        {
            if (steps.Count == 0) return rig ? rig.pose : default;
            // her durumun başlangıç pozu = bir önceki durumun bitiş pozu
            starts.Clear();
            var first = steps[0];
            BirdPose from = first.Evaluate(0f, default);
            float acc = startDelay;
            CurrentIndex = 0; CurrentLocalTime = t - startDelay;
            BirdPose result = from;
            for (int i = 0; i < steps.Count; i++)
            {
                var s = steps[i];
                if (!s) continue;
                bool last = i == steps.Count - 1;
                float lt = t - acc;
                if (lt < s.duration || last)
                {
                    CurrentIndex = i; CurrentLocalTime = Mathf.Max(0f, lt);
                    result = s.Evaluate(Mathf.Max(0f, lt), from);
                    break;
                }
                from = s.Evaluate(s.duration, from);
                acc += s.duration;
            }
            return result;
        }

        public bool Grounded(float t)
        {
            PoseAt(t);
            return Current && Current.Grounded(CurrentLocalTime);
        }
    }
}
