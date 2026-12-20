using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace PocketWatch
{
    /// <summary>
    /// Saatin ibrelerini yönetir.
    /// - Akrep (08:59) ve yelkovan (59. dakika) tamamen sabittir; gösterilen saat hiç ilerlemez.
    /// - Saniye ibresi saat yönünde, kesintisiz ve yumuşak biçimde döner.
    /// - Saniye ibresi her "tik çizgisini" geçtiğinde Ticked olayı tetiklenir. Ses ve görsel vurgu
    ///   bu olaya bağlanır, böylece tik-tak sesi saniye ibresinin hareketiyle senkron kalır.
    /// Saatin metinsel gösterimi (DisplayedTime) bir sabittir ve hiçbir zaman değişmez.
    /// </summary>
    [DisallowMultipleComponent]
    public class ClockHands : MonoBehaviour
    {
        public const int DisplayHour = 8;
        public const int DisplayMinute = 59;
        public const string DisplayedTime = "08:59";

        [Header("Hand transforms (sprite 0° iken saat 12'yi gösterir)")]
        [SerializeField] Transform hourHand;
        [SerializeField] Transform minuteHand;
        [SerializeField] Transform secondHand;

        [Header("Second hand motion")]
        [Tooltip("Saniye ibresinin saat yönünde dönüş hızı (derece/saniye). 6 = dakikada bir tam tur.")]
        [FormerlySerializedAs("minuteDegreesPerSecond")]
        [SerializeField, Range(0f, 90f)] float secondDegreesPerSecond = 6f;

        [Tooltip("Saniye ibresinin başlangıç konumu (saniye, 0 = 12).")]
        [SerializeField, Range(0f, 59f)] float secondStart = 0f;

        [Tooltip("Bir tam turun kaç tik çizgisine bölündüğü. Saniye ibresi her çizgiyi geçtiğinde bir tik/tak olayı oluşur.")]
        [SerializeField, Min(1)] int ticksPerRevolution = 60;

        [Tooltip("Time.timeScale'den bağımsız dönsün mü?")]
        [SerializeField] bool useUnscaledTime = false;

        /// <summary>Tik indeksi ile tetiklenir. Çift = tik, tek = tak.</summary>
        public event Action<int> Ticked;

        double travelledDegrees;
        long lastTickIndex;

        public float SecondDegreesPerSecond
        {
            get => secondDegreesPerSecond;
            set => secondDegreesPerSecond = Mathf.Max(0f, value);
        }

        public float DegreesPerTick => 360f / Mathf.Max(1, ticksPerRevolution);

        /// <summary>08:59 için akrebin saat yönündeki açısı (269.5°).</summary>
        public static float HourAngleClockwise => (DisplayHour % 12 + DisplayMinute / 60f) * 30f;

        /// <summary>Yelkovanın sabit açısı (59 dakika = 354°).</summary>
        public static float MinuteAngleClockwise => DisplayMinute * 6f;

        void OnEnable()
        {
            ApplyFixedHands();
            ApplySecondHand();
        }

        void Update()
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            travelledDegrees += secondDegreesPerSecond * dt;

            ApplyFixedHands(); // akrep ve yelkovan her karede 08:59'a kilitlenir
            ApplySecondHand();

            long tickIndex = (long)Math.Floor(travelledDegrees / DegreesPerTick);
            if (tickIndex > lastTickIndex)
            {
                // Bir karede birden fazla çizgi geçilse bile tek ses çalınır (ses yığılmasını önler).
                lastTickIndex = tickIndex;
                Ticked?.Invoke((int)(tickIndex % int.MaxValue));
            }
        }

        void ApplyFixedHands()
        {
            if (hourHand) hourHand.localRotation = Clockwise(HourAngleClockwise);
            if (minuteHand) minuteHand.localRotation = Clockwise(MinuteAngleClockwise);
        }

        void ApplySecondHand()
        {
            if (!secondHand) return;
            float angle = (float)((secondStart * 6.0 + travelledDegrees) % 360.0);
            secondHand.localRotation = Clockwise(angle);
        }

        // Unity'de pozitif Z dönüşü saat yönünün tersidir, bu yüzden açıyı negatif veriyoruz.
        static Quaternion Clockwise(float degrees) => Quaternion.Euler(0f, 0f, -degrees);

#if UNITY_EDITOR
        void OnValidate()
        {
            if (Application.isPlaying) return;
            travelledDegrees = 0;
            ApplyFixedHands();
            ApplySecondHand();
        }
#endif
    }
}
