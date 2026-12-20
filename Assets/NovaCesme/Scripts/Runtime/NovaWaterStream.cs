using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Musluktan havuza inen ince su akışı ya da havuzun ön kenarından taşan hafif akıntı.
    /// Akış zamanını kendisi tutar ve gölgelendiriciye verir; bileşen kapatılınca bu akış durur, diğerleri etkilenmez.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NovaWaterStream : MonoBehaviour
    {
        [Tooltip("Akış hızı çarpanı.")] public float flowSpeed = 1f;
        [Tooltip("Genel görünürlük.")] [Range(0, 1)] public float opacity = 1f;
        [Tooltip("Görünürlüğün çok yavaş ve hafif nefes alması (taşan akıntıda damla birikmesi hissi). 0 = sabit.")]
        [Range(0, 0.5f)] public float pulse = 0f;
        public float pulsePeriod = 5f;

        SpriteRenderer sr;
        MaterialPropertyBlock mpb;
        float flowTime;
        static readonly int FlowTimeId = Shader.PropertyToID("_FlowTime");

        void OnEnable() { sr = GetComponent<SpriteRenderer>(); mpb ??= new MaterialPropertyBlock(); Push(); }

        void Update()
        {
            // Zaman 0..1000 sn aralığında sarılır; doku döşenebilir olduğundan sarma anında sıçrama olmaz (1000 * hız tam sayıdır).
            flowTime = Mathf.Repeat(flowTime + Time.deltaTime * flowSpeed, 1000f);
            Push();
        }

        void Push()
        {
            if (!sr) return;
            sr.GetPropertyBlock(mpb);
            mpb.SetFloat(FlowTimeId, flowTime);
            sr.SetPropertyBlock(mpb);
            float p = pulse > 0 ? 1f - pulse * (0.5f + 0.5f * Mathf.Sin(flowTime * 2f * Mathf.PI / Mathf.Max(0.1f, pulsePeriod))) : 1f;
            var c = sr.color; c.a = opacity * p; sr.color = c;
        }
    }
}
