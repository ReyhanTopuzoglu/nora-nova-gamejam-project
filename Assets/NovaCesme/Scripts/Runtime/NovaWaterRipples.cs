using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Suyun havuza değdiği noktada küçük, zarif halkalar ve birkaç minik sıçrama damlası.
    /// Ağır partikül sistemi yok: sabit sayıda (havuzlanmış) sprite yeniden kullanılır.
    /// Halkalar perspektife uygun yassı elipstir; havuzun ön kenarının altında kalan kısımları kesilir.
    /// </summary>
    public class NovaWaterRipples : MonoBehaviour
    {
        [Header("Konum (görsel pikseli)")]
        public Vector2 impactPx = new Vector2(766f, 971f);
        [Tooltip("Havuzun ön kenarı: bu y'nin altında halka çizilmez.")] public float rimPx = 981f;

        [Header("Halkalar")]
        public Sprite rippleSprite;
        public Material rippleMaterial;
        public int rippleCount = 4;
        public Vector2 rippleInterval = new Vector2(0.45f, 0.75f);
        public float rippleLife = 1.7f;
        [Tooltip("Başlangıç ve bitiş yarıçapı (piksel).")] public Vector2 rippleRadius = new Vector2(10f, 52f);
        [Tooltip("Dikey basıklık (perspektif).")] public float flatten = 0.17f;
        [Range(0, 1)] public float rippleAlpha = 0.12f;
        public Color rippleColor = new Color(0.93f, 0.95f, 1f);

        [Header("Sıçrama damlaları")]
        public Sprite dropSprite;
        public Material dropMaterial;
        public int dropCount = 8;
        [Tooltip("Saniyedeki damla sayısı.")] public float dropRate = 5f;
        public Vector2 dropUpSpeed = new Vector2(35f, 75f);
        public float dropSideSpeed = 28f;
        public float gravity = 650f;
        public Vector2 dropSize = new Vector2(2.5f, 4f);
        [Range(0, 1)] public float dropAlpha = 0.45f;

        [Header("Köpük")]
        public SpriteRenderer foam;
        [Range(0, 1)] public float foamAlpha = 0.12f;

        public int seed = 5;

        struct Ripple { public SpriteRenderer r; public float age, life, maxR; public bool on; }
        struct Drop { public SpriteRenderer r; public Vector2 p, v; public float size; public bool on; }
        Ripple[] ripples; Drop[] drops;
        float nextRipple, dropAcc, t;
        System.Random rng;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Start()
        {
            rng = new System.Random(seed);
            ripples = new Ripple[rippleCount];
            for (int i = 0; i < rippleCount; i++) ripples[i].r = Make("Ripple_" + i, rippleSprite, rippleMaterial, 22);
            drops = new Drop[dropCount];
            for (int i = 0; i < dropCount; i++) drops[i].r = Make("Splash_" + i, dropSprite, dropMaterial, 24);
            if (rippleMaterial) rippleMaterial.SetFloat("_ClipY", NovaImage.ToWorld(0, rimPx).y);
            // açılışta halkalar sanki hep varmış gibi farklı yaşlarda başlar (ilk karede ani belirme olmaz; alfa zaten yumuşak artar)
            for (int i = 0; i < rippleCount; i++) Spawn(ref ripples[i], i * rippleLife / rippleCount);
            nextRipple = R(rippleInterval.x, rippleInterval.y);
        }

        SpriteRenderer Make(string n, Sprite s, Material m, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = m; r.sortingOrder = order; r.enabled = false;
            return r;
        }

        void Spawn(ref Ripple q, float age)
        {
            q.on = true; q.age = age; q.life = rippleLife * R(0.85f, 1.15f); q.maxR = rippleRadius.y * R(0.8f, 1.1f);
            q.r.transform.localPosition = NovaImage.ToWorld(impactPx + new Vector2(R(-2f, 2f), R(-0.5f, 0.5f)));
            q.r.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            nextRipple -= dt;
            if (nextRipple <= 0f)
            {
                // en yaşlı halkayı yeniden kullan
                int oldest = 0; for (int i = 1; i < rippleCount; i++) if (!ripples[i].on || ripples[i].age > ripples[oldest].age) { oldest = i; if (!ripples[i].on) break; }
                if (!ripples[oldest].on || ripples[oldest].age >= ripples[oldest].life) Spawn(ref ripples[oldest], 0f);
                nextRipple = R(rippleInterval.x, rippleInterval.y);
            }
            float texR = rippleSprite ? rippleSprite.rect.width * 0.5f : 128f;
            for (int i = 0; i < rippleCount; i++)
            {
                ref var q = ref ripples[i];
                if (!q.on) continue;
                q.age += dt;
                float k = Mathf.Clamp01(q.age / q.life);
                if (k >= 1f) { q.on = false; q.r.enabled = false; continue; }
                float rad = Mathf.Lerp(rippleRadius.x, q.maxR, 1f - (1f - k) * (1f - k));   // yavaşlayarak genişler
                float s = rad / texR;
                q.r.transform.localScale = new Vector3(s, s * flatten, 1f);
                float a = Mathf.SmoothStep(0f, 1f, k / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, k));   // yumuşak giriş ve sönüş
                var c = rippleColor; c.a = rippleAlpha * a; q.r.color = c;
            }

            // sıçrama damlaları
            dropAcc += dt * dropRate;
            while (dropAcc >= 1f)
            {
                dropAcc -= 1f;
                for (int i = 0; i < dropCount; i++)
                    if (!drops[i].on)
                    {
                        ref var d = ref drops[i];
                        d.on = true; d.p = impactPx + new Vector2(R(-2f, 2f), -1f);
                        d.v = new Vector2(R(-dropSideSpeed, dropSideSpeed), -R(dropUpSpeed.x, dropUpSpeed.y));
                        d.size = R(dropSize.x, dropSize.y); d.r.enabled = true;
                        break;
                    }
            }
            float texD = dropSprite ? dropSprite.rect.width : 64f;
            for (int i = 0; i < dropCount; i++)
            {
                ref var d = ref drops[i];
                if (!d.on) continue;
                d.v.y += gravity * dt; d.p += d.v * dt;
                if (d.p.y > impactPx.y + 1f && d.v.y > 0) { d.on = false; d.r.enabled = false; continue; }
                d.r.transform.localPosition = NovaImage.ToWorld(d.p);
                float s = d.size / texD; d.r.transform.localScale = new Vector3(s, s, 1f);
                float h = Mathf.Clamp01((impactPx.y - d.p.y) / 6f);          // yüzeye yakınken saydam: yüzeyden doğup yüzeye karışır
                var c = Color.white; c.a = dropAlpha * h; d.r.color = c;
            }

            if (foam)
            {
                float f = 0.75f + 0.25f * Mathf.Sin(t * 5.3f) * Mathf.Sin(t * 2.1f + 1.3f);
                var c = foam.color; c.a = foamAlpha * f; foam.color = c;
            }
        }
    }
}
