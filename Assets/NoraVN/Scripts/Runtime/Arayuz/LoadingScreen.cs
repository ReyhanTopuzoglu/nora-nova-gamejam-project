using NoraDili;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>
    /// Oyun sahnesini arka planda yükler. Çubuk gerçek yükleme ilerlemesini gösterir; gözle izlenebilsin diye
    /// en fazla "maxSpeed" hızıyla ilerler ve gerçek değerin önüne hiç geçmez.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] Image bar; [SerializeField] TMP_Text percent; [SerializeField, Tooltip("Saniyede en fazla ne kadar dolsun (1 = %100).")] float maxSpeed = .8f;
        [Header("Canlandırma")]
        [SerializeField, Tooltip("Çubuğun dolu kısmı. Genişliği ilerlemeye göre değişir, parıltı bunun içinde gezer.")] RectTransform fill; [SerializeField] RectTransform shimmer, hand; [SerializeField, Tooltip("Koşan çocuk: 6 sütun, 2 satır kare.")] RawImage runner; [SerializeField] float runCyclesPerSecond = 1.7f; [SerializeField] TMP_Text label;
        [SerializeField] RectTransform dustRoot; [SerializeField] Image dust, star;
        [Header("Sesler")] [SerializeField, Tooltip("Her ayak basışında biri çalar.")] AudioClip[] stepClips; [SerializeField, Tooltip("Ara sıra bir baloncuk patlar.")] AudioClip[] bubbleClips; [SerializeField] float stepVolume = .32f, bubbleVolume = .28f; AudioSource source; float nextBubble = .6f;
        /// <summary>Çalan ayak ve baloncuk sesi sayısı (testler okur).</summary>
        public int Sounds { get; private set; }
        const int Columns = 6, Rows = 2; const float RunnerOffset = -124;
        struct Puff { public RectTransform r; public Image i; public Vector2 v; public float born, life; }
        readonly System.Collections.Generic.List<Puff> puffs = new System.Collections.Generic.List<Puff>(); int steps = -1; string word;
        /// <summary>Ekrandaki koşu karesi (testler okur).</summary>
        public int Frame { get; private set; }
        public float Shown { get; private set; }
        public float Real { get; private set; }

        IEnumerator Start()
        {
            word = label ? label.text.TrimEnd('.') : ""; if (dust) dust.gameObject.SetActive(false); if (star) star.gameObject.SetActive(false); Draw(); yield return null;
            string scene = string.IsNullOrEmpty(GameManager.PendingScene) ? GameManager.Instance.Config.gameScene : GameManager.PendingScene;
            var op = SceneManager.LoadSceneAsync(scene); op.allowSceneActivation = false;
            while (Shown < 1)
            {
                Real = Mathf.Clamp01(op.progress / .9f);   // Unity, sahne etkinleşmeyi beklerken 0.9'da durur
                Shown = Mathf.MoveTowards(Shown, Real, maxSpeed * Mathf.Min(Time.unscaledDeltaTime, .05f)); Draw(); yield return null;
            }
            yield return new WaitForSecondsRealtime(.25f); op.allowSceneActivation = true;
        }
        void Update()
        {
            if (!runner || !fill) return; float t = Time.timeSinceLevelLoad, width = ((RectTransform)fill.parent).rect.width;
            float cycle = t * runCyclesPerSecond; Frame = (int)(cycle % 1 * Columns * Rows); runner.uvRect = new Rect(Frame % Columns / (float)Columns, 1 - (Frame / Columns + 1) / (float)Rows, 1f / Columns, 1f / Rows);
            fill.anchorMax = new Vector2(Shown, 1); runner.rectTransform.anchoredPosition = new Vector2(Shown * width + RunnerOffset, runner.rectTransform.anchoredPosition.y);
            shimmer.anchoredPosition = new Vector2(Mathf.Repeat(t * 900, width + 500) - 250, 0); hand.localEulerAngles = new Vector3(0, 0, -t * 150);
            label.text = word + "<alpha=#FF>" + (t % 1.2f > .3f ? "." : "<alpha=#00>.") + (t % 1.2f > .6f ? "." : "<alpha=#00>.") + (t % 1.2f > .9f ? "." : "<alpha=#00>.");
            int step = (int)(cycle * 2 + .6f); if (step != steps) { steps = step; Spawn(dust, 1, t); Spawn(star, 2, t); Play(stepClips, stepVolume, .92f, 1.08f); }   // her ayak itişinde toz ve adım sesi
            if (t >= nextBubble) { nextBubble = t + Random.Range(.9f, 1.9f); Play(bubbleClips, bubbleVolume, .9f, 1.15f); }
            for (int k = puffs.Count - 1; k >= 0; k--)
            {
                var p = puffs[k]; float u = (t - p.born) / p.life; if (u >= 1) { Destroy(p.r.gameObject); puffs.RemoveAt(k); continue; }
                p.r.anchoredPosition += p.v * Mathf.Min(Time.deltaTime, .05f); p.r.localScale = Vector3.one * Mathf.Lerp(.55f, 1.15f, Mathf.Sqrt(u)); var c = p.i.color; c.a = 1 - u * u; p.i.color = c;
            }
        }
        void Play(AudioClip[] list, float volume, float lo, float hi)
        {
            if (list == null || list.Length == 0) return; if (!source) { source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0; }
            source.pitch = Random.Range(lo, hi); source.PlayOneShot(list[Random.Range(0, list.Length)], volume); Sounds++;
        }
        void Spawn(Image template, int count, float t)
        {
            for (int k = 0; k < count; k++)
            {
                var i = Instantiate(template, dustRoot); i.gameObject.SetActive(true); var r = i.rectTransform; r.anchoredPosition = runner.rectTransform.anchoredPosition + new Vector2(Random.Range(-95f, -60f), Random.Range(14f, 46f));
                puffs.Add(new Puff { r = r, i = i, v = new Vector2(Random.Range(-190f, -90f), Random.Range(5f, 45f)), born = t, life = Random.Range(.5f, .85f) });
            }
        }
        void Draw() { bar.fillAmount = Shown; percent.text = Dil.T("%" + Mathf.FloorToInt(Shown * 100 + .001f)); }
    }
}
