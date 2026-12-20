using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Çeşmenin tacındaki boş kitabede NOVA yazısının belirmesi:
    /// 1) kitabenin üzerinde çok hafif, sıcak bir ışık ve taş yüzeyinde soldan sağa geçen ince bir parıltı,
    /// 2) harfler sırayla ve yumuşakça taşın içinden belirir (önce taş tonunda, sonra açık sıcak altın),
    /// 3) ışık söner, yazı sabit kalır. Neon ya da güçlü parıltı yok.
    /// Baloncuk ve su animasyonlarından bağımsızdır.
    /// </summary>
    public class NovaInscription : MonoBehaviour
    {
        [Header("Parçalar")]
        public SpriteRenderer glow;
        public SpriteRenderer sweep;
        public SpriteRenderer[] letters;

        [Header("Zamanlama (sn)")]
        public float startDelay = 1.5f;
        public float glowIn = 2.0f;
        public float lettersStart = 2.4f;     // ışık başladıktan sonra
        public float letterDuration = 1.7f;
        public float letterStagger = 0.55f;
        public float glowOutDelay = 0.4f;     // son harf bittikten sonra
        public float glowOut = 2.5f;

        [Header("Görünüm")]
        [Range(0, 1)] public float glowAlpha = 0.2f;
        [Range(0, 1)] public float sweepAlpha = 0.14f;
        public Color glowColor = new Color(1f, 0.86f, 0.64f);
        [Tooltip("Parıltı bandının kitabe üzerinde gezdiği x aralığı (görsel pikseli).")] public Vector2 sweepRangePx = new Vector2(690f, 832f);
        public float sweepYPx = 437f;
        public bool playOnStart = true;

        float t = -1f;
        /// <summary>Ses gibi dış bileşenler için: ışık belirmeye başladı / i. harf belirmeye başladı. Yazı bunlara bağlı değildir.</summary>
        public event System.Action GlowStarted;
        public event System.Action<int> LetterStarted;
        public float Elapsed => t;
        public bool IsComplete { get; private set; }
        public float LettersEnd => startDelay + lettersStart + letterStagger * Mathf.Max(0, letters.Length - 1) + letterDuration;
        public float End => LettersEnd + glowOutDelay + glowOut;

        void Start() { if (playOnStart) Play(); else Apply(0f); }

        public void Play() { t = 0f; IsComplete = false; Apply(0f); }

        void Update()
        {
            if (t < 0f || IsComplete) return;
            float prevT = t;
            t += Time.deltaTime;
            if (prevT < startDelay && t >= startDelay) GlowStarted?.Invoke();
            for (int i = 0; i < letters.Length; i++)
            {
                float ls = startDelay + lettersStart + letterStagger * i;
                if (prevT < ls && t >= ls) LetterStarted?.Invoke(i);
            }
            Apply(t);
            if (t >= End) { IsComplete = true; Apply(End + 1f); }
        }

        /// <summary>Verilen andaki görünümü kurar (deterministik; test ve düzenleyici önizleme için de kullanılır).</summary>
        public void Apply(float time)
        {
            float g = time - startDelay;
            float ramp = Mathf.SmoothStep(0f, 1f, g / glowIn);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (time - LettersEnd - glowOutDelay) / glowOut);
            float ga = g > 0 ? glowAlpha * ramp * fade : 0f;
            if (glow) { var c = glowColor; c.a = ga; glow.color = c; glow.enabled = ga > 0.0005f; }
            if (sweep)
            {
                // ışık bandı harfler belirirken bir kez soldan sağa geçer
                float s0 = startDelay + glowIn * 0.5f, s1 = LettersEnd;
                float k = Mathf.Clamp01((time - s0) / (s1 - s0));
                float sa = sweepAlpha * Mathf.Sin(k * Mathf.PI);
                sweep.transform.localPosition = NovaImage.ToWorld(Mathf.Lerp(sweepRangePx.x, sweepRangePx.y, Mathf.SmoothStep(0, 1, k)), sweepYPx);
                var c = glowColor; c.a = sa; sweep.color = c; sweep.enabled = sa > 0.0005f;
            }
            for (int i = 0; i < letters.Length; i++)
            {
                if (!letters[i]) continue;
                float ls = startDelay + lettersStart + letterStagger * i;
                float r = Mathf.Clamp01((time - ls) / letterDuration);
                r = r * r * (3f - 2f * r);
                // color.r = belirme (gölgelendirici okur), g/b = harfe özgü gürültü kayması, a = 1
                letters[i].color = new Color(r, 0.13f * i, 0.29f * i, 1f);
                letters[i].enabled = r > 0.0005f;
            }
        }
    }
}
