using UnityEngine;

namespace PocketWatch
{
    /// <summary>
    /// Zincir boyunca ilerleyen metalik ışık yansıması. Sabit aralıklarla bir parlaklık dalgası
    /// zincirin başından sonuna akar; her halkanın rengi taban tondan parlak tona yumuşakça geçer.
    /// </summary>
    public class ChainGlint : MonoBehaviour
    {
        [SerializeField] ChainRope chain;
        [SerializeField] Color baseColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        [SerializeField] Color glintColor = Color.white;
        [SerializeField, Min(0.1f)] float travelSeconds = 1.8f;
        [SerializeField, Min(0.5f)] float intervalSeconds = 5f;
        [Tooltip("Parlak bölgenin genişliği (zincir uzunluğuna oranla).")]
        [SerializeField, Range(0.02f, 0.5f)] float glintWidth = 0.12f;

        void Update()
        {
            if (!chain) return;
            var links = chain.Links;
            int count = links.Count;
            if (count == 0) return;

            float cycle = Time.time % intervalSeconds;
            float head = cycle / travelSeconds; // 0..1 aktif, >1 dinlenme
            for (int i = 0; i < count; i++)
            {
                var sr = links[i];
                if (!sr) continue;
                float pos = i / (float)(count - 1);
                float d = Mathf.Abs(pos - Mathf.Lerp(-glintWidth, 1f + glintWidth, head));
                float bump = head <= 1f ? Mathf.Clamp01(1f - d / glintWidth) : 0f;
                sr.color = Color.Lerp(baseColor, glintColor, bump * bump);
            }
        }
    }
}
