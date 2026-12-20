using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Tek bir baloncuk. Hareketi NovaBubbleField yürütür; bu bileşen yalnızca durumunu ve iki görünümünü tutar:
    /// exact = görseldeki haliyle birebir (yalnızca başlangıç yerindeyken anlamlı), clean = süzülürken kullanılan temiz görünüm.
    /// </summary>
    public class NovaBubble : MonoBehaviour
    {
        [Tooltip("Görseldeki başlangıç merkezi (piksel).")] public Vector2 originPx;
        [Tooltip("Görseldeki yarıçap (piksel).")] public float radiusPx = 30f;
        [Tooltip("Görselde zaten var olan baloncuk mu (true), yoksa sonradan sahneye giren mi (false).")] public bool fromIllustration = true;
        public SpriteRenderer exact;
        public SpriteRenderer clean;

        // çalışma durumu (piksel uzayında)
        [HideInInspector] public float baseX, y, speed, driftAmp, driftFreq, driftPhase, breathFreq, age, life;
        [HideInInspector] public float fadeIn;  // 0..1, sonradan girenler için görünürlük
        [HideInInspector] public bool respawned;

        public Vector2 PositionPx => new Vector2(baseX + driftAmp * Mathf.Sin(driftFreq * age + driftPhase), y);
    }
}
