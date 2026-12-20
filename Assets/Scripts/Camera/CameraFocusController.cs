using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PocketWatch
{
    /// <summary>
    /// Kamerayı bir noktaya yaklaştırıp geri döndürür.
    /// Pixel Perfect Camera açıksa yakınlaştırma Assets PPU değerini tam sayı adımlarla büyüterek yapılır;
    /// böylece "Upscale Render Texture" modunda tüm sahne aynı piksel ızgarasında kalır ve pixel art bozulmaz.
    /// Pixel Perfect Camera yoksa orthographicSize ile yumuşak zoom yapılır.
    /// Cinemachine yerine bu küçük script seçildi: tek bir odak hareketi için yeterli ve
    /// Cinemachine sürümleri (2.x / 3.x) arasındaki API farklarından etkilenmiyor.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFocusController : MonoBehaviour
    {
        [SerializeField] PixelPerfectCamera pixelPerfect;

        [Header("Zoom")]
        [SerializeField, Range(1f, 4f)] float zoomFactor = 2f;
        [SerializeField, Min(0.01f)] float zoomInSeconds = 0.9f;
        [SerializeField, Min(0.01f)] float zoomOutSeconds = 1.1f;
        [SerializeField] AnimationCurve easing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Odak noktasına eklenecek küçük kaydırma (dünya birimi).")]
        [SerializeField] Vector2 focusOffset = Vector2.zero;

        public bool IsMoving { get; private set; }
        public bool IsFocused { get; private set; }

        Camera cam;
        Vector3 homePosition;
        int basePPU;
        float baseOrthoSize;
        float currentZoom = 1f;
        Coroutine moveRoutine;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (!pixelPerfect) pixelPerfect = GetComponent<PixelPerfectCamera>();
            homePosition = transform.position;
            basePPU = pixelPerfect ? pixelPerfect.assetsPPU : 0;
            baseOrthoSize = cam.orthographicSize;
        }

        public void FocusOn(Vector3 worldPoint)
        {
            var target = new Vector3(worldPoint.x + focusOffset.x, worldPoint.y + focusOffset.y, homePosition.z);
            StartMove(target, zoomFactor, zoomInSeconds);
            IsFocused = true;
        }

        public void ReturnToHome()
        {
            StartMove(homePosition, 1f, zoomOutSeconds);
            IsFocused = false;
        }

        void StartMove(Vector3 target, float zoom, float seconds)
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = StartCoroutine(MoveRoutine(target, zoom, seconds));
        }

        IEnumerator MoveRoutine(Vector3 targetPos, float targetZoom, float seconds)
        {
            IsMoving = true;
            Vector3 startPos = transform.position;
            float startZoom = currentZoom;
            float t = 0f;

            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / seconds);
                float k = easing.Evaluate(t);
                transform.position = Vector3.LerpUnclamped(startPos, targetPos, k);
                ApplyZoom(Mathf.LerpUnclamped(startZoom, targetZoom, k));
                yield return null;
            }

            IsMoving = false;
            moveRoutine = null;
        }

        void ApplyZoom(float zoom)
        {
            currentZoom = zoom;
            if (pixelPerfect && pixelPerfect.enabled && basePPU > 0)
                pixelPerfect.assetsPPU = Mathf.Max(1, Mathf.RoundToInt(basePPU * zoom));
            else
                cam.orthographicSize = baseOrthoSize / Mathf.Max(0.01f, zoom);
        }
    }
}
