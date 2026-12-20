using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Üst kenarından asılı perdeyi rüzgârda kıpırdatır. Aşağı indikçe salınım büyür.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public class PerdeRuzgar : MonoBehaviour
    {
        [Tooltip("En alttaki salınım (m)")] public float guc = 0.16f; public float hiz = 1.1f;
        Mesh m; Vector3[] v0, v; float ust, boy;
        void Start() { m = GetComponent<MeshFilter>().mesh; m.MarkDynamic(); v0 = m.vertices; v = new Vector3[v0.Length]; ust = m.bounds.max.y; boy = m.bounds.size.y; }
        void OnDestroy() { if (m) Destroy(m); }
        void Update()
        {
            float t = Time.time * hiz, esinti = 0.55f + 0.75f * Mathf.PerlinNoise(t * 0.35f, 3.7f);
            for (int i = 0; i < v.Length; i++)
            {
                var p = v0[i]; float a = (ust - p.y) / boy, k = a * a * guc * esinti;
                v[i] = p + new Vector3(k * Mathf.Sin(t * 1.3f - a * 2.4f), k * 0.25f * Mathf.Sin(t * 2.1f + p.x * 3f), -k * (0.7f + Mathf.Sin(t * 1.7f - a * 3.2f + p.x * 4f)));
            }
            m.vertices = v; m.RecalculateNormals();
        }
    }
}
