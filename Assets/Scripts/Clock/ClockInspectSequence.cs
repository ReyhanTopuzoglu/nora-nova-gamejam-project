using System.Collections;
using UnityEngine;

namespace PocketWatch
{
    /// <summary>
    /// Tıklama sonrası "inceleme" akışı:
    /// 1) Kamera saate yaklaşır  2) Tik-tak sesi belirginleşir  3) Camda kısa parlama
    /// 4) Birkaç saniye sonra kamera eski konumuna döner, ses normale iner.
    /// Bu sınıf sadece koordinasyon yapar; her davranış kendi bileşeninde yaşar.
    /// </summary>
    public class ClockInspectSequence : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] ClockClickDetector clickDetector;
        [Tooltip("Boş bırakılırsa ana kameradaki CameraFocusController aranır.")]
        [SerializeField] CameraFocusController cameraFocus;
        [Tooltip("Kameranın odaklanacağı nokta (genelde kadranın merkezi).")]
        [SerializeField] Transform focusPoint;
        [SerializeField] TickTockAudio tickTockAudio;
        [SerializeField] GlassGlint glassGlint;
        [Tooltip("Saatin küçük sarsılma animasyonu (zincir buna tepki verir).")]
        [SerializeField] Animator watchAnimator;
        [SerializeField] string nudgeTrigger = "Nudge";

        [Header("Timing")]
        [Tooltip("Kamera yaklaşmaya başladıktan kaç saniye sonra cam parlasın.")]
        [SerializeField, Min(0f)] float flashDelay = 0.35f;
        [Tooltip("Yakınlaşma tamamlandıktan sonra saatin incelendiği süre.")]
        [SerializeField, Min(0f)] float inspectSeconds = 3f;

        public bool IsInspecting { get; private set; }

        int nudgeHash;

        void Awake()
        {
            nudgeHash = Animator.StringToHash(nudgeTrigger);
            if (!cameraFocus && Camera.main) cameraFocus = Camera.main.GetComponent<CameraFocusController>();
            if (!focusPoint) focusPoint = transform;
        }

        void OnEnable()
        {
            if (clickDetector) clickDetector.Clicked += BeginInspect;
        }

        void OnDisable()
        {
            if (clickDetector) clickDetector.Clicked -= BeginInspect;
        }

        public void BeginInspect()
        {
            if (IsInspecting) return;
            StartCoroutine(InspectRoutine());
        }

        IEnumerator InspectRoutine()
        {
            IsInspecting = true;

            if (watchAnimator && HasTrigger(watchAnimator, nudgeHash)) watchAnimator.SetTrigger(nudgeHash);
            if (cameraFocus) cameraFocus.FocusOn(focusPoint.position);
            if (tickTockAudio) tickTockAudio.SetEmphasis(true);

            yield return new WaitForSeconds(flashDelay);
            if (glassGlint) glassGlint.Flash();

            while (cameraFocus && cameraFocus.IsMoving) yield return null;
            yield return new WaitForSeconds(inspectSeconds);

            if (cameraFocus) cameraFocus.ReturnToHome();
            if (tickTockAudio) tickTockAudio.SetEmphasis(false);

            while (cameraFocus && cameraFocus.IsMoving) yield return null;
            IsInspecting = false;
        }

        static bool HasTrigger(Animator animator, int hash)
        {
            if (!animator.runtimeAnimatorController) return false;
            foreach (var p in animator.parameters)
                if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Trigger) return true;
            return false;
        }
    }
}
