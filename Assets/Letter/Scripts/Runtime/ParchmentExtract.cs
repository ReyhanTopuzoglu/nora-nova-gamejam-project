using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Katlı parşömeni zarfın içinden yavaşça çıkarır (zarfa göre yerel), sonra okuma pozuna (dünya) taşır.
    /// Parşömen zarftan tamamen çıkınca sıralaması zarfın önüne alınır.
    /// </summary>
    public class ParchmentExtract : LetterStep
    {
        public Transform parchment;
        [Tooltip("Zarf (parşömenin ebeveyni). Çıkış hareketi bu uzayda yapılır.")]
        public Transform envelopeSpace;
        public Vector3 insideLocal = new Vector3(0f, 0.96f, 0f);
        public Vector3 outsideLocal = new Vector3(0f, 3.0f, 0f);
        public float insideScale = 0.85f;
        [Tooltip("Okuma pozu (dünya). Boşsa readPosition kullanılır.")]
        public Transform readPose;
        public Vector3 readPosition = new Vector3(0f, 0.6f, 0f);
        public float readScale = 1f;
        [Range(0.1f, 0.9f)] public float riseFraction = 0.5f;

        public RendererOrderGroup sortingGroup;
        public int insideOrder = 20;
        public int outsideOrder = 70;
        [Tooltip("Parşömenin alt kenarı zarf ağzını geçtiği an (çıkış oranı).")]
        [Range(0f, 1f)] public float clearAt = 0.97f;

        void Reset() { duration = 3.2f; }

        public override void Evaluate(float t)
        {
            if (!parchment || !envelopeSpace) return;
            float p = t < 0f ? 0f : Progress(t);
            float rise = LetterEase.InOutSine(p / riseFraction);
            float move = LetterEase.InOutCubic((p - riseFraction) / (1f - riseFraction));

            Vector3 localRise = Vector3.Lerp(insideLocal, outsideLocal, rise);
            Vector3 worldRise = envelopeSpace.TransformPoint(localRise);
            Quaternion worldRiseRot = envelopeSpace.rotation;
            float envScale = envelopeSpace.lossyScale.x;

            Vector3 readPos = readPose ? readPose.position : readPosition;
            Quaternion readRot = readPose ? readPose.rotation : Quaternion.identity;

            parchment.position = Vector3.Lerp(worldRise, readPos, move);
            parchment.rotation = Quaternion.Slerp(worldRiseRot, readRot, move);
            float s = Mathf.Lerp(insideScale * envScale, readScale, move);
            // ebeveyn ölçeğini telafi et
            float parentScale = parchment.parent ? parchment.parent.lossyScale.x : 1f;
            float ls = s / Mathf.Max(1e-4f, parentScale);
            parchment.localScale = new Vector3(ls, ls, 1f);

            if (sortingGroup) sortingGroup.Order = (t >= 0f && (rise >= clearAt || move > 0f)) ? outsideOrder : insideOrder;
        }
    }
}
