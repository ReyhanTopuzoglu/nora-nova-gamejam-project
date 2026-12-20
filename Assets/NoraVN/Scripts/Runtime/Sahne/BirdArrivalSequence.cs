using UnityEngine;

namespace NoraVN
{
    /// <summary>Kuş uzaktan uçarak geçer, sonra ağzında mektupla yakına gelir. Bitince mektup sahnesi açılır.</summary>
    public class BirdArrivalSequence : CutsceneSequence
    {
        [Header("Zamanlama (saniye)")]
        [SerializeField] float flyAt = .5f; [SerializeField] float flyEnd = 3.3f; [SerializeField, Tooltip("Kuş mektupla yakına gelir.")] float nearAt = 3.5f; [SerializeField] float nearEnd = 4.7f; [SerializeField] float endAt = 7.4f;
        [Header("Parçalar")]
        [SerializeField] RectTransform stage, background, flying, near; [SerializeField] AudioSource effects, water;
        [SerializeField] AudioClip farCall, nearCall, fold; [SerializeField] AudioClip[] flaps;
        static readonly Vector2 NearSpot = new Vector2(-960, -540);   // görselin sol alt köşesi ekranın sol alt köşesinde
        float clock, flapPhase; int cue, flap; bool running;
        public float Clock => clock;
        public int CallCount { get; private set; }

        void Start() { Place(); Pose(); if (!FindFirstObjectByType<CutscenePlayer>()) Begin(); }
        /// <summary>Kuş hikâyede iki kez gelir: ilkinde çeşmeye, sonunda kabullenmenin ardından Nora'nın bulunduğu yere. Arka plan düğümden alınır, su sesi yalnızca çeşmede duyulur.</summary>
        void Place()
        {
            var story = FindFirstObjectByType<StoryManager>(); var bg = story && story.Node ? story.Node.background : null; if (!bg || !bg.sprite) return;
            background.GetComponent<UnityEngine.UI.Image>().sprite = bg.sprite; if (bg.id != "Cesme") water.volume = 0;
        }
        protected override void OnBegin() { running = true; water.Play(); }
        void Update()
        {
            var r = ((RectTransform)stage.parent).rect; stage.localScale = Vector3.one * Mathf.Max(r.width / 1920, r.height / 1080);
            if (!running) return; float dt = Mathf.Min(Time.deltaTime, .05f); clock += dt;
            bool beating = clock > flyAt && clock < nearEnd; if (beating) { flapPhase += dt * 2.3f; if (flapPhase >= flap + 1) { effects.PlayOneShot(flaps[flap % flaps.Length], clock < nearAt ? .55f : .85f); flap++; } }
            if (cue == 0 && clock > flyAt + .7f) { cue++; CallCount++; effects.PlayOneShot(farCall, .9f); }
            if (cue == 1 && clock > nearEnd - .2f) { cue++; effects.PlayOneShot(fold, .7f); }
            if (cue == 2 && clock > nearEnd + .5f) { cue++; CallCount++; effects.PlayOneShot(nearCall, 1); }
            if (clock >= endAt) Finished = true; Pose();
        }
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        void Pose()
        {
            background.localScale = Vector3.one * Mathf.Lerp(1.02f, 1.1f, S(0, endAt, clock));
            float u = Mathf.InverseLerp(flyAt, flyEnd, clock), beat = Mathf.Cos(flapPhase * Mathf.PI * 2); flying.gameObject.SetActive(u > 0 && u < 1);
            flying.anchoredPosition = new Vector2(Mathf.Lerp(-1250, 1500, u), 250 - 330 * Mathf.Sin(u * Mathf.PI * .8f) + 260 * u + beat * 16); flying.localScale = new Vector3(1, .91f + .09f * beat, 1) * Mathf.Lerp(.35f, 1.05f, u); flying.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(-12, 14, u));
            float n = S(nearAt, nearEnd, clock), settle = Mathf.Exp(-Mathf.Max(0, clock - nearEnd) * 2.5f) * Mathf.Sin(Mathf.Max(0, clock - nearEnd) * 7) * 12, breath = Mathf.Sin(clock * 1.9f) * 5 * n;
            near.gameObject.SetActive(clock > nearAt); near.anchoredPosition = NearSpot + new Vector2(Mathf.Lerp(-1750, -40, n) + settle, Mathf.Lerp(-260, -30, n) + breath); near.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(16, 0, n) + settle * .06f);
        }
    }
}
