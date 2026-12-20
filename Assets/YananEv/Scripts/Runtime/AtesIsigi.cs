using UnityEngine;

namespace Nora.YananEv
{
    /// <summary>Alevin çevreye düşen titrek turuncu ışığı (HouseFire'daki FireLight titremesinin 3B Light karşılığı).</summary>
    [RequireComponent(typeof(Light))]
    public class AtesIsigi : MonoBehaviour
    {
        public float guc = 6f; [Range(0f, 1f)] public float titreme = 0.35f; public float hiz = 5f; public float tohum;
        [Range(0f, 2f)] public float carpan = 1f;
        [Tooltip("Işığın kaynağı da hafifçe gezinir: gölgeler dalgalanır (m)")] public float gezinme = 0.05f;
        Light isik; Vector3 ev;
        void Awake() { isik = GetComponent<Light>(); ev = transform.localPosition; }
        void Update()
        {
            float w = Time.time * hiz;
            float n = Mathf.PerlinNoise(tohum * 13.7f + 0.3f, w) * 0.7f + Mathf.PerlinNoise(tohum * 5.1f + 9f, w * 2.7f) * 0.3f;
            isik.intensity = guc * carpan * (1f - titreme + titreme * 2f * n);
            if (gezinme > 0f) transform.localPosition = ev + new Vector3(Mathf.PerlinNoise(tohum, w * 0.8f) - 0.5f, Mathf.PerlinNoise(tohum + 40f, w * 0.7f) - 0.5f, Mathf.PerlinNoise(tohum + 80f, w * 0.8f) - 0.5f) * (2f * gezinme);
        }
    }
}
