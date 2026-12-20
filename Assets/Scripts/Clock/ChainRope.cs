using System.Collections.Generic;
using UnityEngine;

namespace PocketWatch
{
    /// <summary>
    /// Saat zincirini ayrı sprite halkalarından oluşturur ve hafif bir Verlet ip simülasyonu ile hareket ettirir.
    /// - Başlangıç noktası saatin kurma halkasına (startAnchor) bağlıdır; saat hareket edince zincir tepki verir.
    /// - Bitiş noktası (endAnchor) zincirin yere yaslandığı yerdir; zincir aradaki boşlukta doğal olarak sarkar.
    /// - Rastgelelik yok: salınım deterministik sinüs dalgalarıyla verilir, böylece hareket sakin ve kontrollü kalır.
    /// Halka sprite'ları (A: önden, B: yandan) değiştirilerek gerçek pixel art'a geçilebilir.
    /// </summary>
    public class ChainRope : MonoBehaviour
    {
        [Header("Anchors")]
        [SerializeField] Transform startAnchor;
        [SerializeField] Transform endAnchor;
        [Tooltip("Kapalıysa zincirin ucu serbest sallanır.")]
        [SerializeField] bool pinEnd = true;

        [Header("Shape")]
        [SerializeField, Min(2)] int segmentCount = 44;
        [Tooltip("Bir halkanın boyu (dünya birimi). 32 PPU'da 5 piksel = 0.15625.")]
        [SerializeField, Min(0.01f)] float segmentLength = 0.15625f;

        [Header("Link sprites")]
        [SerializeField] Sprite linkSpriteA;
        [SerializeField] Sprite linkSpriteB;
        [SerializeField] Material linkMaterial;
        [SerializeField] int sortingOrder = -10;
        [Tooltip("Halka sprite'ının çizildiği açı (derece). 0 = yatay çizilmiş. Işık ve gölge bu açıya göre çizildiğinden halkalar yalnızca aradaki fark kadar döner.")]
        [SerializeField] float spriteAngle = 0f;
        [Tooltip("Yandan görünen (tek sıra) halkaların çizim sırasına eklenir; 1 ise önden görünen halkaların içinden geçiyor gibi üstte durur.")]
        [SerializeField] int oddLinkOrderOffset = 0;
        [SerializeField] List<SpriteRenderer> links = new List<SpriteRenderer>();

        [Header("Simulation")]
        [SerializeField] float gravity = -6f;
        [SerializeField, Range(0.9f, 1f)] float damping = 0.985f;
        [SerializeField, Range(1, 40)] int constraintIterations = 16;
        [SerializeField, Range(30, 240)] int stepsPerSecond = 60;

        [Header("Idle sway (deterministik)")]
        [SerializeField, Range(0f, 2f)] float swayStrength = 0.35f;
        [SerializeField, Range(0.05f, 2f)] float swayFrequency = 0.3f;

        Vector2[] points;
        Vector2[] previous;
        float accumulator;
        float simTime;

        public IReadOnlyList<SpriteRenderer> Links => links;

        void Awake()
        {
            if (links.Count != segmentCount) RebuildLinks();
            ResetPoints();
            SettleNow(180);
        }

        void Update()
        {
            float step = 1f / stepsPerSecond;
            accumulator = Mathf.Min(accumulator + Time.deltaTime, step * 8);
            while (accumulator >= step)
            {
                Simulate(step);
                accumulator -= step;
            }
        }

        void LateUpdate() => ApplyToLinks();

        /// <summary>Editörde veya başlangıçta zinciri durgun hale getirir.</summary>
        public void SettleNow(int steps)
        {
            if (points == null || points.Length != segmentCount + 1) ResetPoints();
            float step = 1f / stepsPerSecond;
            for (int i = 0; i < steps; i++) Simulate(step, includeSway: false);
            for (int i = 0; i < points.Length; i++) previous[i] = points[i];
            ApplyToLinks();
        }

        /// <summary>Halka GameObject'lerini yeniden üretir (Builder ve Inspector bağlam menüsü kullanır).</summary>
        [ContextMenu("Rebuild Links")]
        public void RebuildLinks()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            links.Clear();

            for (int i = 0; i < segmentCount; i++)
            {
                var go = new GameObject($"Link_{i:00}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0) ? linkSpriteA : linkSpriteB;
                sr.sortingOrder = sortingOrder + (i % 2 == 0 ? 0 : oddLinkOrderOffset);
                if (linkMaterial) sr.sharedMaterial = linkMaterial;
                links.Add(sr);
            }
            ResetPoints();
        }

        void ResetPoints()
        {
            int count = segmentCount + 1;
            points = new Vector2[count];
            previous = new Vector2[count];

            Vector2 a = StartPos;
            Vector2 b = endAnchor ? (Vector2)endAnchor.position : a + Vector2.down * segmentLength * segmentCount;
            float slack = Mathf.Max(0f, segmentLength * segmentCount - Vector2.Distance(a, b));

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector2 p = Vector2.Lerp(a, b, t) + Vector2.down * Mathf.Sin(t * Mathf.PI) * slack * 0.5f;
                points[i] = previous[i] = p;
            }
        }

        Vector2 StartPos => startAnchor ? (Vector2)startAnchor.position : (Vector2)transform.position;

        void Simulate(float dt, bool includeSway = true)
        {
            if (points == null) return;
            int last = points.Length - 1;
            simTime += dt;

            float sway = 0f;
            if (includeSway)
            {
                float w = simTime * Mathf.PI * 2f * swayFrequency;
                sway = (Mathf.Sin(w) + 0.35f * Mathf.Sin(w * 2.3f + 1.3f)) * swayStrength;
            }

            for (int i = 1; i <= last; i++)
            {
                if (pinEnd && i == last) break;
                Vector2 p = points[i];
                Vector2 velocity = (p - previous[i]) * damping;
                previous[i] = p;
                float weight = Mathf.Sin(i / (float)last * Mathf.PI); // salınım ortada en güçlü
                Vector2 accel = new Vector2(sway * weight, gravity);
                points[i] = p + velocity + accel * dt * dt;
            }

            points[0] = StartPos;
            if (pinEnd && endAnchor) points[last] = endAnchor.position;

            for (int k = 0; k < constraintIterations; k++)
            {
                for (int i = 0; i < last; i++)
                {
                    Vector2 delta = points[i + 1] - points[i];
                    float dist = delta.magnitude;
                    if (dist < 1e-5f) continue;
                    Vector2 correction = delta * ((dist - segmentLength) / dist);

                    bool lockA = i == 0;
                    bool lockB = pinEnd && i + 1 == last;
                    if (lockA && lockB) continue;
                    if (lockA) points[i + 1] -= correction;
                    else if (lockB) points[i] += correction;
                    else
                    {
                        points[i] += correction * 0.5f;
                        points[i + 1] -= correction * 0.5f;
                    }
                }
            }
        }

        void ApplyToLinks()
        {
            if (points == null) return;
            int n = Mathf.Min(links.Count, points.Length - 1);
            for (int i = 0; i < n; i++)
            {
                var link = links[i];
                if (!link) continue;
                Vector2 a = points[i], b = points[i + 1];
                Vector2 dir = b - a;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                var t = link.transform;
                t.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, transform.position.z);
                t.rotation = Quaternion.Euler(0f, 0f, angle - spriteAngle);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (!startAnchor || !endAnchor) return;
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.6f);
            Gizmos.DrawLine(startAnchor.position, endAnchor.position);
        }
#endif
    }
}
