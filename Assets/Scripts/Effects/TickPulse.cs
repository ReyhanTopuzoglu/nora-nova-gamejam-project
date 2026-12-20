using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PocketWatch
{
    /// <summary>
    /// Her tik anında küçük görsel vurgu: kadran merkezindeki sıcak bir Light 2D kısa süre parlar,
    /// isteğe bağlı olarak bir transform (ör. merkez kapağı) çok hafif büyüyüp eski haline döner.
    /// Ses ile aynı ClockHands.Ticked olayını dinlediği için görsel ve ses senkrondur.
    /// </summary>
    public class TickPulse : MonoBehaviour
    {
        [SerializeField] ClockHands clockHands;

        [Header("Light pulse")]
        [SerializeField] Light2D pulseLight;
        [SerializeField, Min(0f)] float restIntensity = 0f;
        [SerializeField, Min(0f)] float tickIntensity = 0.45f;
        [SerializeField, Min(0f)] float tockIntensity = 0.3f;
        [SerializeField, Min(0.01f)] float decaySeconds = 0.2f;

        [Header("Scale punch (isteğe bağlı)")]
        [SerializeField] Transform punchTarget;
        [SerializeField, Range(0f, 0.3f)] float punchAmount = 0.08f;

        float pulse01;
        float pulsePeak;
        Vector3 punchBaseScale = Vector3.one;

        void Awake()
        {
            if (punchTarget) punchBaseScale = punchTarget.localScale;
        }

        void OnEnable()
        {
            if (clockHands) clockHands.Ticked += OnTicked;
        }

        void OnDisable()
        {
            if (clockHands) clockHands.Ticked -= OnTicked;
        }

        void OnTicked(int index)
        {
            pulse01 = 1f;
            pulsePeak = (index & 1) == 0 ? tickIntensity : tockIntensity;
        }

        void Update()
        {
            pulse01 = Mathf.MoveTowards(pulse01, 0f, Time.deltaTime / decaySeconds);
            float eased = pulse01 * pulse01;

            if (pulseLight) pulseLight.intensity = restIntensity + pulsePeak * eased;
            if (punchTarget) punchTarget.localScale = punchBaseScale * (1f + punchAmount * eased);
        }
    }
}
