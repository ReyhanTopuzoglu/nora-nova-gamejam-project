using System.Collections;
using UnityEngine;

namespace PocketWatch
{
    /// <summary>
    /// Cam üzerindeki parıltılar:
    /// - Belirli aralıklarla (sabit süre) camın üzerinden geçen ince bir ışık şeridi.
    /// - Flash(): tıklamada camın tamamında kısa, güçlü bir parlama + hızlı şerit geçişi.
    /// Şerit bir SpriteMask (cam şekli) içinde kalır, böylece camın dışına taşmaz.
    /// </summary>
    public class GlassGlint : MonoBehaviour
    {
        [Header("Periodic sweep")]
        [SerializeField] SpriteRenderer glintStrip;
        [Tooltip("Şeridin başlangıç ve bitiş noktası (bu objeye göre yerel).")]
        [SerializeField] Vector2 sweepFrom = new Vector2(-1.5f, 0.6f);
        [SerializeField] Vector2 sweepTo = new Vector2(1.5f, -0.6f);
        [SerializeField, Min(0.05f)] float sweepSeconds = 1.1f;
        [SerializeField, Min(0.5f)] float intervalSeconds = 7f;
        [SerializeField, Min(0f)] float firstDelay = 2f;
        [SerializeField, Range(0f, 1f)] float sweepAlpha = 0.45f;

        [Header("Flash (tıklama)")]
        [SerializeField] SpriteRenderer flashOverlay;
        [SerializeField, Min(0.05f)] float flashSeconds = 0.5f;
        [SerializeField, Range(0f, 1f)] float flashAlpha = 0.7f;
        [SerializeField] AnimationCurve flashCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f));

        float nextSweepTime;
        Coroutine sweepRoutine;
        Coroutine flashRoutine;

        void Start()
        {
            SetAlpha(glintStrip, 0f);
            SetAlpha(flashOverlay, 0f);
            nextSweepTime = Time.time + firstDelay;
        }

        void Update()
        {
            if (Time.time < nextSweepTime || sweepRoutine != null) return;
            sweepRoutine = StartCoroutine(Sweep(sweepSeconds, sweepAlpha));
            nextSweepTime = Time.time + intervalSeconds;
        }

        public void Flash()
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());

            if (sweepRoutine != null) StopCoroutine(sweepRoutine);
            sweepRoutine = StartCoroutine(Sweep(sweepSeconds * 0.5f, 1f));
            nextSweepTime = Time.time + intervalSeconds;
        }

        IEnumerator Sweep(float seconds, float peakAlpha)
        {
            if (!glintStrip) { sweepRoutine = null; yield break; }
            var t = glintStrip.transform;
            float k = 0f;
            while (k < 1f)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / seconds);
                t.localPosition = Vector2.Lerp(sweepFrom, sweepTo, k);
                SetAlpha(glintStrip, Mathf.Sin(k * Mathf.PI) * peakAlpha);
                yield return null;
            }
            SetAlpha(glintStrip, 0f);
            sweepRoutine = null;
        }

        IEnumerator FlashRoutine()
        {
            float k = 0f;
            while (k < 1f)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / flashSeconds);
                SetAlpha(flashOverlay, flashCurve.Evaluate(k) * flashAlpha);
                yield return null;
            }
            SetAlpha(flashOverlay, 0f);
            flashRoutine = null;
        }

        static void SetAlpha(SpriteRenderer sr, float a)
        {
            if (!sr) return;
            var c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}
