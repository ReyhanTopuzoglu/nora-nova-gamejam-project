using TMPro;
using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// TextMeshPro metnini mürekkep gibi soldan sağa, harf harf yumuşakça belirtir.
    /// Metnin kendisi ve konumu TMP bileşeninde durur; metni değiştirmek için yalnızca Text alanını düzenle.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class InkTextReveal : LetterStep
    {
        [Tooltip("Aynı anda kaç harfin geçişte olacağı.")]
        public float softness = 7f;
        [Tooltip("Belirirken harfin dikey kayması (dünya birimi).")]
        public float settle = 0.035f;
        [Range(0f, 1f)] [SerializeField] float progress;

        TMP_Text text;
        public float CurrentProgress => progress;

        void Reset() { duration = 3.2f; }

        TMP_Text Text => text ? text : (text = GetComponent<TMP_Text>());

        public override void Evaluate(float t)
        {
            progress = t < 0f ? 0f : LetterEase.InOutSine(Progress(t));
            Apply();
        }

        public void SetProgress(float p) { progress = Mathf.Clamp01(p); Apply(); }

        void OnEnable() { TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged); }
        void OnDisable() { TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged); }
        bool applying;
        void OnTextChanged(Object o) { if (!applying && o == Text) Apply(); }

        public void Apply()
        {
            var tmp = Text; if (!tmp || applying) return;
            applying = true;
            try
            {
                tmp.ForceMeshUpdate();
                var info = tmp.textInfo;
                int n = info.characterCount;
                float head = progress * (n + softness);
                for (int i = 0; i < n; i++)
                {
                    var ch = info.characterInfo[i];
                    if (!ch.isVisible) continue;
                    float a = LetterEase.Clamp01((head - i) / softness);
                    a = a * a * (3f - 2f * a);
                    int mi = ch.materialReferenceIndex, vi = ch.vertexIndex;
                    var cols = info.meshInfo[mi].colors32;
                    var verts = info.meshInfo[mi].vertices;
                    byte alpha = (byte)Mathf.RoundToInt(ch.color.a * a);
                    for (int k = 0; k < 4; k++) { var c = cols[vi + k]; c.a = alpha; cols[vi + k] = c; }
                    float dy = (1f - a) * settle;
                    for (int k = 0; k < 4; k++) verts[vi + k] += new Vector3(0f, -dy, 0f);
                }
                tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32 | TMP_VertexDataUpdateFlags.Vertices);
            }
            finally { applying = false; }
        }
    }
}
