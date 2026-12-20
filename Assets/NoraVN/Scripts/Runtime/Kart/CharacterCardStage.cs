using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>
    /// Bir karakterin hareketli kart sahnesi (prefab). Kendi kamerasıyla küçük bir dokuya çizilir, kart penceresi o dokuyu gösterir.
    /// Yalnızca açık olan kartın sahnesi vardır: kart kapanınca parçacıklar ve animasyon durur, sahne ve dokusu silinir.
    /// </summary>
    public class CharacterCardStage : MonoBehaviour
    {
        [Serializable] public class Layer { public Transform transform; [Tooltip("Kamera kayınca ne kadar ters yöne kayar (0: uzak, sabit).")] public float parallax; [Tooltip("Kendi yavaş sürüklenmesi (birim).")] public float drift; [NonSerialized] public Vector3 home; }
        [SerializeField] Camera cam; [SerializeField] Animator animator; [SerializeField] CardFigure figure; [SerializeField] Transform figureRoot;
        [SerializeField] List<ParticleSystem> particles = new List<ParticleSystem>(); [SerializeField] List<Layer> layers = new List<Layer>();
        [Header("Giriş (saniye)")] [SerializeField] float backgroundFade = .45f; [SerializeField] float figureDelay = .22f, figureFade = .55f, particleDelay = .5f; [SerializeField, Tooltip("Karakter bu kadar aşağıdan gelir (birim).")] float figureRise = .14f;
        [Header("Göz kırpma (saniye)")] [SerializeField] bool blinks = true; [SerializeField] float blinkMin = 2.4f, blinkMax = 5.6f; [SerializeField, Range(0, 1)] float doubleBlink = .16f;
        [Header("Çok yavaş kamera süzülmesi")] [SerializeField] Vector2 sway = new Vector2(.09f, .05f); [SerializeField] float swaySeconds = 19;

        static readonly int Kirp = Animator.StringToHash("Kirp"); RenderTexture texture; float clock, nextBlink; Vector3 figureHome; bool running;
        public Camera Camera => cam; public CardFigure Figure => figure; public bool Running => running; public RenderTexture Texture => texture; public Animator Animator => animator;
        public int BlinkCount { get; private set; } public bool Blinks => blinks;
        public int ParticleCount { get { int n = 0; foreach (var p in particles) n += p.particleCount; return n; } }

        /// <summary>Kart açılırken: arka plan belirir, karakter gelir, parçacıklar başlar.</summary>
        public void Open(RawImage target)
        {
            var r = target.rectTransform.rect; texture = new RenderTexture(Mathf.RoundToInt(r.width * 2), Mathf.RoundToInt(r.height * 2), 16) { name = "Kart_" + name }; cam.targetTexture = texture; cam.aspect = r.width / r.height; target.texture = texture; target.enabled = true;
            figureHome = figureRoot.localPosition; foreach (var l in layers) l.home = l.transform.localPosition; nextBlink = UnityEngine.Random.Range(1.6f, 2.6f); running = true; StartCoroutine(Intro(target));
        }
        IEnumerator Intro(RawImage target)
        {
            bool started = false; float end = Mathf.Max(backgroundFade, figureDelay + figureFade, particleDelay) + .01f; var c = figure.Renderer.color;
            for (float t = 0; t < end; t += Mathf.Min(Time.deltaTime, .05f))
            {
                target.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, t / backgroundFade)); float k = Mathf.SmoothStep(0, 1, (t - figureDelay) / figureFade); c.a = k; figure.Renderer.color = c; figureRoot.localPosition = figureHome + Vector3.down * (figureRise * (1 - k));
                if (!started && t >= particleDelay) { started = true; foreach (var p in particles) p.Play(false); } yield return null;
            }
            target.color = Color.white; c.a = 1; figure.Renderer.color = c; figureRoot.localPosition = figureHome; if (!started) foreach (var p in particles) p.Play(false);
        }
        /// <summary>Kart kapanmaya başlarken: yeni parçacık çıkmaz, animasyon olduğu yerde durur.</summary>
        public void Pause() { if (!running) return; running = false; StopAllCoroutines(); foreach (var p in particles) p.Stop(false, ParticleSystemStopBehavior.StopEmitting); animator.speed = 0; figure.enabled = false; }
        void OnDestroy() { if (!texture) return; if (cam) cam.targetTexture = null; texture.Release(); Destroy(texture); }

        void Update()
        {
            if (!running) return; clock += Time.deltaTime; float a = clock * Mathf.PI * 2 / swaySeconds; var k = new Vector2(Mathf.Sin(a) * sway.x, Mathf.Sin(a * .63f) * sway.y);
            for (int i = 0; i < layers.Count; i++) { var l = layers[i]; l.transform.localPosition = l.home - (Vector3)(k * l.parallax) + Vector3.right * (l.drift * Mathf.Sin(clock * .21f + i * 1.9f)); }
            if (blinks && clock >= nextBlink) { animator.SetTrigger(Kirp); BlinkCount++; nextBlink = clock + (UnityEngine.Random.value < doubleBlink ? .34f : UnityEngine.Random.Range(blinkMin, blinkMax)); }
        }
    }
}
