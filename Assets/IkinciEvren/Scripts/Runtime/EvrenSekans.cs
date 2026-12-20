using UnityEngine;
using UnityEngine.Events;

namespace IkinciEvren
{
    /// <summary>
    /// İkinci evren tanıtım sekansının saati. Bütün öğeler yalnızca bu zamana göre hesaplanır; bu yüzden
    /// Edit modunda "Önizleme" kaydırıcısıyla her an görülebilir ve video kaydı birebir aynı çıkar.
    /// </summary>
    [ExecuteAlways]
    public class EvrenSekans : MonoBehaviour
    {
        public EvrenAsama[] stages = new EvrenAsama[0];
        [Tooltip("Son aşamadan sonra tam kadrajda bekleme (saniye).")] public float hold = 1f;
        [Range(0.25f, 2f)] public float speed = 1f;
        public bool playOnStart = true, loop = false;
        [Tooltip("Çerçeve kenarındaki sisin açıldığı aşama ve aralığı.")] public EvrenAsama rimStage; public Vector2 rimWindow = new Vector2(0f, 0.6f);
        [Tooltip("Edit modunda gösterilen an (saniye).")] public float previewTime = 999f;
        public UnityEvent onFinished;
        public EvrenKamera cameraRig; public EvrenSes sound;
        public float CurrentTime { get; private set; }
        public bool IsPlaying { get; private set; }
        EvrenOge[] items; EvrenSis[] mists;

        public float Length { get { float e = 0; foreach (var s in stages) if (s) e = Mathf.Max(e, s.End); return e + hold; } }
        public float RimOpening(float t) => rimStage ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(rimWindow.x, rimWindow.y, rimStage.Normalized(t))) : 1f;

        void OnEnable() { items = null; }
        void Start() { if (Application.isPlaying && playOnStart) Play(); }
        public void Play() { CurrentTime = 0f; IsPlaying = true; }
        public void Pause() => IsPlaying = false;
        public void Resume() => IsPlaying = true;

        void Update()
        {
            if (!Application.isPlaying) { Evaluate(Mathf.Clamp(previewTime, 0f, Length)); return; }
            if (IsPlaying)
            {
                bool before = CurrentTime < Length;
                CurrentTime += Time.deltaTime * speed;
                if (before && CurrentTime >= Length) { onFinished?.Invoke(); if (loop) CurrentTime = 0f; }   // bittikten sonra su ve duman hafifçe yaşamaya devam eder
            }
            Evaluate(CurrentTime);
            if (sound) sound.Evaluate(CurrentTime, this, IsPlaying);
        }

        public void Refresh() => items = null;
        public void Evaluate(float t)
        {
            if (items == null) { items = GetComponentsInChildren<EvrenOge>(true); mists = GetComponentsInChildren<EvrenSis>(true); }
            foreach (var i in items) if (i && i.gameObject.activeInHierarchy) i.Evaluate(t, this);
            foreach (var m in mists) if (m && m.gameObject.activeInHierarchy) m.Evaluate(t);
            if (cameraRig) cameraRig.Evaluate(t);
        }
    }
}
