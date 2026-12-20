using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Nora.Letter
{
    /// <summary>
    /// Mektup sahnesinin akışını yönetir:
    /// 1) Geliş (otomatik) 2) Bekleme (mühür ipucu) 3) Mühre tıklanınca açılış zinciri.
    /// Her aşama, başlangıç saniyesi verilmiş LetterStep listesidir. Sıra Inspector'dan değiştirilebilir.
    /// </summary>
    public class LetterSequence : MonoBehaviour
    {
        [Serializable]
        public class Cue
        {
            public LetterStep step;
            [Tooltip("Aşamanın başından itibaren saniye.")]
            public float start;
        }

        [Header("Aşamalar")]
        public List<Cue> arrival = new List<Cue>();
        public List<Cue> opening = new List<Cue>();
        [Tooltip("Oyuncu mühre tıklamadan önce döngüde çalışan adımlar (ILetterIdle).")]
        public List<MonoBehaviour> idle = new List<MonoBehaviour>();

        [Header("Etkileşim")]
        public LetterClickTarget sealTarget;
        public bool playOnStart = true;
        [Tooltip("Bekleme efektlerinin açılış başladıktan sonra sönme süresi.")]
        public float idleFadeOut = 0.35f;

        [Header("Olaylar")]
        public UnityEvent onArrived = new UnityEvent();
        public UnityEvent onOpeningStarted = new UnityEvent();
        public UnityEvent onOpeningFinished = new UnityEvent();

        float arrivalClock = -1f;
        float openingClock = -1f;
        bool arrivedRaised, finishedRaised;

        public float ArrivalLength => Length(arrival);
        public float OpeningLength => Length(opening);
        public bool HasArrived => arrivalClock >= ArrivalLength;
        public bool IsOpening => openingClock >= 0f;
        public bool IsFinished => openingClock >= OpeningLength;
        public bool CanOpen => HasArrived && !IsOpening;
        public float ArrivalTime => arrivalClock;
        public float OpeningTime => openingClock;

        static float Length(List<Cue> cues)
        {
            float l = 0f;
            foreach (var c in cues) if (c != null && c.step) l = Mathf.Max(l, c.start + c.step.Duration);
            return l;
        }

        void OnEnable()
        {
            if (sealTarget) sealTarget.Clicked += HandleSealClicked;
        }

        void OnDisable()
        {
            if (sealTarget) sealTarget.Clicked -= HandleSealClicked;
        }

        void Start()
        {
            ResetToStart();
            if (playOnStart) Play();
        }

        void HandleSealClicked() => Open();

        /// <summary>Gelişi baştan başlatır.</summary>
        public void Play()
        {
            arrivalClock = 0f; openingClock = -1f; arrivedRaised = finishedRaised = false;
            Evaluate(arrivalClock, openingClock);
        }

        public void ResetToStart()
        {
            arrivalClock = -1f; openingClock = -1f; arrivedRaised = finishedRaised = false;
            Evaluate(-1f, -1f);
        }

        /// <summary>Mühür açılışını başlatır. Geliş bitmeden çağrılırsa yok sayılır.</summary>
        public bool Open()
        {
            if (!CanOpen) return false;
            openingClock = 0f;
            if (sealTarget) sealTarget.Interactable = false;
            onOpeningStarted?.Invoke();
            return true;
        }

        void Update()
        {
            if (arrivalClock < 0f) return;
            float dt = Time.deltaTime;
            arrivalClock += dt;
            if (openingClock >= 0f) openingClock += dt;
            Evaluate(arrivalClock, openingClock);

            if (!arrivedRaised && HasArrived)
            {
                arrivedRaised = true;
                if (sealTarget) sealTarget.Interactable = true;
                onArrived?.Invoke();
            }
            if (!finishedRaised && IsFinished)
            {
                finishedRaised = true;
                onOpeningFinished?.Invoke();
            }
        }

        /// <summary>
        /// Bütün adımları verilen zamanlara göre poza getirir. arrivalTime/openingTime &lt; 0 "henüz başlamadı" demektir.
        /// Önizleme kaydı ve testler bu metodu doğrudan çağırır.
        /// </summary>
        public void Evaluate(float arrivalTime, float openingTime)
        {
            foreach (var c in arrival)
                if (c != null && c.step) c.step.Evaluate(arrivalTime < 0f ? -1f : arrivalTime - c.start);

            float arrivedFor = arrivalTime - ArrivalLength;
            float idleWeight = 0f, idleTime = 0f;
            if (arrivalTime >= 0f && arrivedFor >= 0f)
            {
                idleTime = arrivedFor;
                idleWeight = openingTime < 0f ? LetterEase.Clamp01(arrivedFor / 0.6f)
                                              : 1f - LetterEase.Clamp01(openingTime / Mathf.Max(0.01f, idleFadeOut));
            }
            foreach (var mb in idle)
                if (mb is ILetterIdle i) i.EvaluateIdle(idleTime, idleWeight);

            foreach (var c in opening)
                if (c != null && c.step) c.step.Evaluate(openingTime < 0f ? -1f : openingTime - c.start);
        }

        /// <summary>Önizleme/test için saatleri dışarıdan ayarlar (Update de devam ettirir).</summary>
        public void SetClocks(float arrivalTime, float openingTime)
        {
            arrivalClock = arrivalTime; openingClock = openingTime;
            arrivedRaised = HasArrived; finishedRaised = IsFinished;
            if (sealTarget) sealTarget.Interactable = CanOpen;
            Evaluate(arrivalClock, openingClock);
        }
    }
}
