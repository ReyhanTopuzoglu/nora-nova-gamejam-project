using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Ortografik kamerayı bir kadrajdan diğerine yumuşakça taşır ve yakınlaştırır.</summary>
    public class CameraFocusStep : LetterStep
    {
        public Camera targetCamera;
        public Vector3 fromPosition = new Vector3(0f, 0f, -10f);
        public float fromSize = 3.3f;
        public Vector3 toPosition = new Vector3(0f, 0.6f, -10f);
        public float toSize = 2.85f;
        [Header("İsteğe bağlı ara kadraj (parşömen zarftan çıkarken)")]
        public bool useMid = true;
        [Range(0.05f, 0.95f)] public float midAt = 0.5f;
        public Vector3 midPosition = new Vector3(0f, 0.6f, -10f);
        public float midSize = 3.6f;

        void Reset() { duration = 2.2f; targetCamera = GetComponent<Camera>(); }

        public override void Evaluate(float t)
        {
            var cam = targetCamera ? targetCamera : Camera.main;
            if (!cam) return;
            float p = t < 0f ? 0f : Progress(t);
            if (useMid)
            {
                if (p < midAt)
                {
                    float k = LetterEase.InOutSine(p / midAt);
                    cam.transform.position = Vector3.Lerp(fromPosition, midPosition, k);
                    cam.orthographicSize = Mathf.Lerp(fromSize, midSize, k);
                }
                else
                {
                    float k = LetterEase.InOutSine((p - midAt) / (1f - midAt));
                    cam.transform.position = Vector3.Lerp(midPosition, toPosition, k);
                    cam.orthographicSize = Mathf.Lerp(midSize, toSize, k);
                }
                return;
            }
            float e = LetterEase.InOutSine(p);
            cam.transform.position = Vector3.Lerp(fromPosition, toPosition, e);
            cam.orthographicSize = Mathf.Lerp(fromSize, toSize, e);
        }
    }
}
