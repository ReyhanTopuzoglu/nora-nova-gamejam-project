using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PocketWatch
{
    /// <summary>
    /// Metal gövde üzerinde kontrollü ışık geçişi: küçük bir URP Point Light 2D, sabit aralıklarla
    /// gövdenin üst yayı boyunca soldan sağa kayar ve yoğunluğu yumuşakça artıp azalır.
    /// Sprite-Lit materyal kullanan gövde, kurma kolu ve zincir bu ışığa doğal tepki verir.
    /// </summary>
    public class MetalSheen : MonoBehaviour
    {
        [SerializeField] Light2D sheenLight;
        [Tooltip("Yayın merkezi (genelde saat gövdesi).")]
        [SerializeField] Transform center;
        [SerializeField, Min(0f)] float radius = 1.3f;
        [Tooltip("Derece, +X ekseninden saat yönünün tersine. 150 → sol üst, 30 → sağ üst.")]
        [SerializeField] float startAngle = 155f;
        [SerializeField] float endAngle = 25f;
        [SerializeField, Min(0.1f)] float travelSeconds = 2.4f;
        [SerializeField, Min(0.5f)] float intervalSeconds = 9f;
        [SerializeField, Min(0f)] float firstDelay = 3.5f;
        [SerializeField, Min(0f)] float peakIntensity = 1.4f;

        float cycleStart;

        void Start()
        {
            cycleStart = Time.time + firstDelay;
            if (sheenLight) sheenLight.intensity = 0f;
        }

        void Update()
        {
            if (!sheenLight || !center) return;

            float elapsed = Time.time - cycleStart;
            if (elapsed < 0f) { sheenLight.intensity = 0f; return; }
            if (elapsed > intervalSeconds) { cycleStart += intervalSeconds; elapsed -= intervalSeconds; }

            float k = elapsed / travelSeconds;
            if (k > 1f) { sheenLight.intensity = 0f; return; }

            float angle = Mathf.Lerp(startAngle, endAngle, k) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            sheenLight.transform.position = center.position + offset;
            sheenLight.intensity = Mathf.Sin(k * Mathf.PI) * peakIntensity;
        }
    }
}
