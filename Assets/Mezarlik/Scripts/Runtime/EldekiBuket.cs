using Nora.YananEv;
using UnityEngine;

namespace Nora.Mezarlik
{
    /// <summary>Elde taşınan buketin yürüyüşe ve bakışa göre hafif salınımı.</summary>
    public class EldekiBuket : MonoBehaviour
    {
        public OyuncuKontrol oyuncu; public Transform bakis; public float salinim = 0.012f, gecikme = 0.25f;
        Vector3 yer, kay; Quaternion don, sonBakis; float yol;
        void Awake() { yer = transform.localPosition; don = transform.localRotation; sonBakis = bakis.rotation; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; yol += oyuncu.YatayHiz * dt * 3.6f; float g = Mathf.Clamp01(oyuncu.YatayHiz / oyuncu.yurume);
            Vector3 d = (Quaternion.Inverse(sonBakis) * bakis.rotation).eulerAngles; sonBakis = bakis.rotation; var hedef = new Vector3(-Mathf.DeltaAngle(0f, d.y), Mathf.DeltaAngle(0f, d.x), 0f) * (0.0016f * gecikme / Mathf.Max(dt, 0.004f) * 0.12f);
            kay = Vector3.Lerp(kay, Vector3.ClampMagnitude(hedef, 0.045f), 1f - Mathf.Exp(-7f * dt));
            transform.localPosition = yer + kay + new Vector3(Mathf.Cos(yol) * salinim * 0.6f, -Mathf.Abs(Mathf.Sin(yol)) * salinim, 0f) * g + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * 0.0025f);
            transform.localRotation = don * Quaternion.Euler(kay.y * 120f, kay.x * 120f, Mathf.Cos(yol) * 1.2f * g);
        }
    }
}
