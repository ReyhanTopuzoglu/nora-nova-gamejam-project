using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Çatı katından düşüş, Nora'nın gözünden: saat alınır, tahta gıcırdar ve kırılır, aşağı düşülür, yere çarpılır.</summary>
    public class FallSequence : CutsceneSequence
    {
        [Header("Zamanlama (saniye)")]
        [SerializeField, Tooltip("Sahnenin başladığı an. Saat önceki düğümde alındığı için elde başlar; 0 yapılırsa yerden alınışı da oynar.")] float startAt = 2.8f;
        [SerializeField, Tooltip("Saat yerden alınmaya başlar.")] float takeAt = 1.6f; [SerializeField, Tooltip("İlk gıcırtı ve hafif sarsıntı.")] float creakAt = 3.3f;
        [SerializeField, Tooltip("Tahta kırılır: büyük darbe.")] float breakAt = 4.3f; [SerializeField, Tooltip("Çatlaktan boşluğa geçilir.")] float dropAt = 5f; [SerializeField, Tooltip("Yere çarpma.")] float hitAt = 8.2f; [SerializeField] float endAt = 9.8f;
        [Header("His")]
        [SerializeField, Range(0, 2), Tooltip("Bütün ekran sarsıntılarını çarpar. 0: sarsıntı yok.")] float shake = 1; [SerializeField, Range(0, 1), Tooltip("Darbe parlamalarının gücü.")] float flashStrength = .8f;
        [Header("Parçalar")]
        [SerializeField] RectTransform stage, room, watch, opening; [SerializeField] Image floorPatch, dark, flash, glow; [SerializeField] RectTransform streakRoot, splinterRoot; [SerializeField] Image streakTemplate; [SerializeField] Image[] splinterTemplates;
        [SerializeField] AudioSource effects, wind; [SerializeField] AudioClip take, creak, crack, hit;

        static readonly Vector2 WatchSpot = new Vector2(-70, -360), Crack = new Vector2(330, -440);   // 1920x1080 görselde, ortaya göre
        class Bit { public RectTransform r; public Image i; public Vector2 v; public float spin, born, life; }
        readonly List<Bit> bits = new List<Bit>(); readonly List<(RectTransform r, Image i, float x, float speed, float offset)> streaks = new List<(RectTransform, Image, float, float, float)>();
        float clock, trauma; int played; bool running; Vector2 watchHome;
        public float Clock => clock;
        public int ImpactCount { get; private set; }
        /// <summary>O anki sarsıntının piksel olarak büyüklüğü.</summary>
        public float ShakeAmount { get; private set; }

        void Start()
        {
            watchHome = watch.anchoredPosition; floorPatch.enabled = false; opening.gameObject.SetActive(false); streakTemplate.gameObject.SetActive(false); foreach (var t in splinterTemplates) t.gameObject.SetActive(false);
            var rnd = new System.Random(859); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            for (int k = 0; k < 46; k++) { var i = Instantiate(streakTemplate, streakRoot); i.gameObject.SetActive(true); var r = i.rectTransform; r.sizeDelta = new Vector2(R(3, 9), R(260, 760)); streaks.Add((r, i, R(-1150, 1150), R(2200, 4600), R(0, 2400))); }
            streakRoot.gameObject.SetActive(false); clock = startAt; if (startAt > takeAt) played = 1; Pose(0);
            if (!FindFirstObjectByType<CutscenePlayer>()) Begin();   // sahne tek başına açıldıysa
        }
        protected override void OnBegin() => running = true;

        void Update()
        {
            float root = ((RectTransform)stage.parent).rect.width, h = ((RectTransform)stage.parent).rect.height; stage.localScale = Vector3.one * Mathf.Max(root / 1920, h / 1080);
            if (!running) return; float dt = Mathf.Min(Time.deltaTime, .05f); clock += dt;
            Cue(0, takeAt, () => Play(take, .7f)); Cue(1, creakAt, () => { Play(creak, .8f); trauma = .38f; }); Cue(2, breakAt, () => { Play(crack, 1); trauma = 1; ImpactCount++; Burst(26, Crack, 1100); }); Cue(3, dropAt - .3f, () => wind.Play()); Cue(4, dropAt, () => Burst(16, new Vector2(0, -700), 300)); Cue(5, hitAt, () => { wind.Stop(); Play(hit, 1); trauma = 1.25f; ImpactCount++; });
            if (clock >= endAt) Finished = true;
            trauma = Mathf.Max(0, trauma - dt * (clock > hitAt ? .95f : clock > breakAt && clock < dropAt ? .5f : .8f)); Pose(dt);
        }
        void Cue(int no, float at, System.Action act) { if (played == no && clock >= at) { played++; act(); } }
        void Play(AudioClip c, float v) { if (c) effects.PlayOneShot(c, v); }
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Pose(float dt)
        {
            float t = clock; bool falling = t >= dropAt;
            // --- sarsıntı: hızlı titreşim; düşerken buna yavaş bir savrulma eklenir
            float q = shake * trauma * trauma, f = t * 23; var jolt = new Vector2(Mathf.PerlinNoise(f, 1) - .5f, Mathf.PerlinNoise(2, f) - .5f) * 2 * q * new Vector2(95, 120); float roll = (Mathf.PerlinNoise(f * .8f, 7) - .5f) * 2 * q * 5;
            if (falling && t < hitAt) { float a = shake * Mathf.Lerp(8, 20, S(dropAt, hitAt, t)); jolt += new Vector2(Mathf.PerlinNoise(t * 11, 3) - .5f, Mathf.PerlinNoise(4, t * 11) - .5f) * 2 * a; roll += Mathf.Sin(t * 2.3f) * 3 * shake; }
            ShakeAmount = jolt.magnitude; stage.anchoredPosition = jolt; stage.localEulerAngles = new Vector3(0, 0, roll);

            // --- oda: önce saate yaklaş, sonra geri çekil, kırılınca çatlağın içine gir
            if (!falling)
            {
                float z = Mathf.Lerp(1.14f, 1.95f, S(0, takeAt + .3f, t)); var look = Vector2.Lerp(Vector2.zero, WatchSpot, S(0, takeAt, t)); z = Mathf.Lerp(z, 1.4f, S(takeAt + .3f, creakAt, t)); look = Vector2.Lerp(look, new Vector2(60, -150), S(takeAt + .3f, creakAt, t));
                float d = Mathf.Clamp01((t - breakAt) / (dropAt - breakAt)); d = d * d * d; z = Mathf.Lerp(z, 13, d); look = Vector2.Lerp(look, Crack, Mathf.Sqrt(d)); var lim = new Vector2(960, 540) * (1 - Mathf.Min(1, (1.09f + .24f * q) / z)); look = new Vector2(Mathf.Clamp(look.x, -lim.x, lim.x), Mathf.Clamp(look.y, -lim.y, lim.y));
                room.localScale = Vector3.one * z; room.localEulerAngles = new Vector3(0, 0, -26 * d); room.anchoredPosition = room.localRotation * (-look * z);
            }
            room.gameObject.SetActive(!falling); dark.color = new Color(.035f, .02f, .06f, falling ? 1 : Mathf.Clamp01((t - dropAt + .28f) / .28f));

            // --- saat: yerden göze kadar kalkar, kırılınca elden fırlar, düşerken yanımızda döner
            float up = S(takeAt, takeAt + 1.2f, t); floorPatch.enabled = t >= takeAt; if (t < takeAt) { watch.SetParent(room, false); watch.anchoredPosition = watchHome; watch.localScale = Vector3.one; watch.localRotation = Quaternion.identity; }
            else
            {
                if (watch.parent == room) { watch.SetParent(stage, true); watch.SetSiblingIndex(opening.GetSiblingIndex() + 1); from = watch.anchoredPosition; fromScale = watch.localScale.x; }
                var pos = Vector2.Lerp(from, new Vector2(0, -40 + Mathf.Sin(t * 1.7f) * 8), up); float sc = Mathf.Lerp(fromScale, 2.5f, up), rot = Mathf.Sin(t * 1.1f) * 3 * up;
                if (t > breakAt) { float b = t - breakAt, w = S(0, .7f, b); pos = Vector2.Lerp(pos, new Vector2(Mathf.Sin(b * 1.5f) * 260, 130 + Mathf.Sin(b * 2.1f) * 90), w); sc = Mathf.Lerp(sc, 1.5f - .12f * b, w); rot += 150 * b * w; }
                if (t > hitAt) { float b = t - hitAt; pos += new Vector2(300 * b, 500 * b - 2600 * b * b); }
                watch.anchoredPosition = pos; watch.localScale = Vector3.one * sc; watch.localEulerAngles = new Vector3(0, 0, rot);
            }
            // --- boşluk: yukarıda küçülen çatı katı, akan çizgiler, aşağıdan yükselen ışık
            opening.gameObject.SetActive(falling); streakRoot.gameObject.SetActive(falling && t < hitAt + .06f); glow.enabled = falling;
            if (falling)
            {
                float u = Mathf.InverseLerp(dropAt, hitAt, t), k = 1.5f / (1 + 24 * u * u + 5 * u); opening.localScale = Vector3.one * k; opening.anchoredPosition = new Vector2(Mathf.Sin(u * 5) * 60, Mathf.Lerp(60, 330, u)); opening.localEulerAngles = new Vector3(0, 0, -26 - 95 * u);
                foreach (var s in streaks) { float y = Mathf.Repeat(s.offset + (t - dropAt) * s.speed * (.5f + u), 2400) - 1200; s.r.anchoredPosition = new Vector2(s.x, y); s.i.color = new Color(.86f, .8f, 1, .34f * S(0, .12f, u) * Mathf.Clamp01(Mathf.Abs(s.x) / 500 + .15f)); }
                glow.color = new Color(.62f, .46f, .95f, .75f * u * u); glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(.6f, 1.5f, u);
            }
            // --- parlamalar ve son karartma
            float p = 0; if (t > breakAt) p = .34f * Mathf.Exp(-(t - breakAt) * 9); var fc = new Color(1, .9f, .72f); if (t > hitAt) { p = Mathf.Exp(-(t - hitAt) * 3.2f); fc = new Color(.88f, .8f, 1); } flash.color = new Color(fc.r, fc.g, fc.b, p * flashStrength);
            if (t > hitAt) { float e = 1 - S(hitAt + .1f, hitAt + 1.1f, t); opening.localScale *= e; glow.color *= new Color(1, 1, 1, e); var wi = watch.GetComponent<Image>(); wi.color = new Color(1, 1, 1, e); }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; float age = t - b.born; if (age > b.life || t > hitAt + .3f) { Destroy(b.r.gameObject); bits.RemoveAt(i); continue; }
                if (!falling) b.v += Vector2.down * 1500 * dt; else b.v = Vector2.Lerp(b.v, new Vector2(b.v.x * .6f, 420), dt * 2); b.r.anchoredPosition += b.v * dt; b.r.Rotate(0, 0, b.spin * dt); b.i.color = new Color(1, 1, 1, Mathf.Clamp01((b.life - age) * 2)) * new Color(falling ? .62f : 1, falling ? .55f : 1, falling ? .8f : 1, 1);
            }
        }
        Vector2 from; float fromScale;
        void Burst(int n, Vector2 at, float power)
        {
            if (at == Crack) at = new Vector2(Random.Range(-40f, 120f), -380); for (int k = 0; k < n; k++)
            {
                var i = Instantiate(splinterTemplates[k % splinterTemplates.Length], splinterRoot); i.gameObject.SetActive(true); var r = i.rectTransform; r.anchoredPosition = at + new Vector2(Random.Range(-520f, 520f), Random.Range(-60f, 60f)); r.localScale = Vector3.one * Random.Range(.5f, 1.7f); r.localEulerAngles = new Vector3(0, 0, Random.Range(0, 360f));
                bits.Add(new Bit { r = r, i = i, v = new Vector2(Random.Range(-.7f, .7f), Random.Range(.5f, 1.3f)) * power, spin = Random.Range(-420f, 420f), born = clock, life = Random.Range(1.2f, 3.4f) });
            }
        }
    }
}
