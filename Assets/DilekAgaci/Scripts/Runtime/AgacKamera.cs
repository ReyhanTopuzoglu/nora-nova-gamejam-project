using UnityEngine;

namespace DilekAgaci
{
    /// <summary>Ağacı karşıdan gören perspektif kamera. Başlangıçta kadraj illüstrasyonun tamamıdır; çok yavaş yaklaşır.</summary>
    [RequireComponent(typeof(Camera))]
    public class AgacKamera : MonoBehaviour
    {
        public const float Uzaklik = 18f;
        public static float Fov => 2f * Mathf.Atan(AgacRuzgar.W * 9f / 16f / AgacRuzgar.PPU * .5f / Uzaklik) * Mathf.Rad2Deg;
        [Range(0, 3), Tooltip("Sahne boyunca ağaca yaklaşma (birim). 0: kamera tamamen sabit.")] public float yaklasma = .9f;
        [Tooltip("Yaklaşma süresi (saniye).")] public float sure = 11f;
        [Tooltip("Yaklaşırken yana/yukarı kayma (birim).")] public Vector2 kayma = new Vector2(.08f, .05f);

        public void Evaluate(float t)
        {
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / Mathf.Max(.1f, sure)));
            GetComponent<Camera>().fieldOfView = Fov;
            transform.localPosition = new Vector3(kayma.x * k, kayma.y * k, -Uzaklik + yaklasma * k);
        }
    }
}
