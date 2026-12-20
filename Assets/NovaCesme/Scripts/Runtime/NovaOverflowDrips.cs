using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Havuzun ön kenarından taşan ince akıntının ucunda, ara sıra oluşup düşen küçük damla.
    /// Şelale değil: tek damla, seyrek, küçük. Taşma akıntısının kendisi ayrı bir NovaWaterStream'dir.
    /// </summary>
    public class NovaOverflowDrips : MonoBehaviour
    {
        [Tooltip("Damlanın biriktiği nokta: havuz çanağının alt ucu (görsel pikseli).")] public Vector2 formPx = new Vector2(713f, 1079f);
        [Tooltip("Damlanın düştüğü taş çıkıntı (görsel pikseli y).")] public float landPx = 1099f;
        public SpriteRenderer drop;
        public SpriteRenderer splash;
        public Vector2 interval = new Vector2(1.6f, 2.6f);
        public float growTime = 0.9f;
        public float gravity = 900f;
        public float size = 4f;
        [Range(0, 1)] public float alpha = 0.6f;
        public int seed = 3;

        /// <summary>Damla taşa değdiğinde (ses için). Damla buna bağlı değildir.</summary>
        public event System.Action Landed;

        enum S { Wait, Grow, Fall, Land }
        S state; float timer, y, vy;
        System.Random rng;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Start() { rng = new System.Random(seed); state = S.Wait; timer = R(0.3f, 1f); Show(0f, 0f, 0f); }

        void Update()
        {
            float dt = Time.deltaTime;
            timer -= dt;
            switch (state)
            {
                case S.Wait:
                    Show(0f, 0f, 0f);
                    if (timer <= 0f) { state = S.Grow; timer = growTime; }
                    break;
                case S.Grow:
                {
                    float k = 1f - Mathf.Clamp01(timer / growTime);
                    y = formPx.y + k * 1.5f;
                    Show(Mathf.SmoothStep(0, 1, k) * alpha, Mathf.Lerp(0.4f, 1f, k), 0f);
                    if (timer <= 0f) { state = S.Fall; vy = 0f; }
                    break;
                }
                case S.Fall:
                    vy += gravity * dt; y += vy * dt;
                    Show(alpha, 1f, 0f);
                    if (y >= landPx) { state = S.Land; timer = 0.35f; y = landPx; Landed?.Invoke(); }
                    break;
                case S.Land:
                {
                    float k = 1f - Mathf.Clamp01(timer / 0.35f);
                    Show(0f, 0f, (1f - k) * alpha * 0.7f, 1f + k * 1.5f);
                    if (timer <= 0f) { state = S.Wait; timer = R(interval.x, interval.y); }
                    break;
                }
            }
        }

        void Show(float a, float scale, float splashA, float splashScale = 1f)
        {
            if (drop)
            {
                drop.enabled = a > 0.001f;
                drop.transform.localPosition = NovaImage.ToWorld(formPx.x, y);
                float s = size * scale / drop.sprite.rect.width;
                drop.transform.localScale = new Vector3(s, s * 1.25f, 1f);
                drop.color = new Color(0.92f, 0.95f, 1f, a);
            }
            if (splash)
            {
                splash.enabled = splashA > 0.001f;
                splash.transform.localPosition = NovaImage.ToWorld(formPx.x, landPx);
                float s = 5f * splashScale / splash.sprite.rect.width;
                splash.transform.localScale = new Vector3(s * 1.8f, s * 0.5f, 1f);
                splash.color = new Color(0.92f, 0.95f, 1f, splashA);
            }
        }
    }
}
