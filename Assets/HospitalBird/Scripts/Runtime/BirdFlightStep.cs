using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Aşama 1: gökyüzünden pencereye uçuş. Kadraj dışından girer, pervaza yaklaştıkça yavaşlar.</summary>
    public class BirdFlightStep : BirdStep
    {
        [Tooltip("Uçuş yolu (kübik Bezier): başlangıç, iki kontrol noktası, yaklaşma noktası.")]
        public Transform p0, p1, p2, p3;
        public float flapHzStart = 2.4f, flapHzEnd = 1.7f;
        [Tooltip("Ortada kanatlar açık kısa bir süzülme (saniye aralığı, 0..1 oranında).")]
        public Vector2 glide = new Vector2(0.42f, 0.58f);

        Vector2 P(float u) => BirdEase.Bezier(p0.position, p1.position, p2.position, p3.position, u);

        /// <summary>Kanat çırpma fazı: süzülmede yavaşlar; birikimli hesaplandığı için kesinti olmaz.</summary>
        public float Phase(float t)
        {
            // frekansı zamanla değişen faz: integral, küçük adımlarla
            float ph = 0f; int n = 64; float dt = Mathf.Max(0f, t) / n;
            for (int i = 0; i < n; i++)
            {
                float tt = (i + 0.5f) * dt; float x = tt / duration;
                float hz = Mathf.Lerp(flapHzStart, flapHzEnd, x);
                float g = BirdEase.Bump(x, glide.x - 0.04f, glide.y + 0.04f);
                ph += hz * (1f - 0.92f * g) * dt;
            }
            return ph * 6.2832f;
        }

        public override BirdPose Evaluate(float t, BirdPose from)
        {
            float x = BirdEase.C01(t / duration);
            // hız: başta sabit, sonda belirgin yavaşlama (konmaya hazırlık)
            float u = Mathf.Lerp(x, BirdEase.OutCubic(x), 0.55f);
            Vector2 pos = P(u);
            Vector2 ahead = P(Mathf.Min(1f, u + 0.02f)) - P(Mathf.Max(0f, u - 0.02f));
            float climb = Mathf.Atan2(ahead.y, Mathf.Abs(ahead.x) + 1e-4f) * Mathf.Rad2Deg;

            float ph = Phase(t);
            float g = BirdEase.Bump(x, glide.x - 0.04f, glide.y + 0.04f);       // süzülme ağırlığı
            float s = Mathf.Sin(ph), c = Mathf.Cos(ph);
            // aşağı vuruş biraz daha uzun ve güçlü: asimetrik dalga
            float stroke = s + 0.18f * Mathf.Sin(2f * ph + 0.6f);
            var p = new BirdPose
            {
                position = pos,
                bodyAngle = -30f + climb * 0.35f + 3f * s * (1 - g),
                crouch = 0f,
                neckOffset = new Vector2(0.03f, -0.02f),
                headAngle = 24f - climb * 0.3f - 2.5f * s * (1 - g),
                wingOpen = 1f,
                // yukarı vuruş ~ -32°, aşağı vuruş ~ +78°; süzülmede kanat hafif yukarıda açık durur
                wingAngle = Mathf.Lerp(23f + 55f * stroke, -6f + 4f * Mathf.Sin(t * 2.1f), g),
                wingFan = Mathf.Lerp(10f + 2f * c, 11.5f, g),
                wingLag = Mathf.Lerp(-9f * c, 2f, g),
                wingReach = Mathf.Lerp(0.86f + 0.14f * s, 1f, g),
                legTuck = 1f,
                legReach = 0f,
                tailBend = -0.22f + 0.05f * s,
                tailSway = 0.05f, tailPhase = ph * 0.5f + 1f,
                tasselAngle = -14f + 6f * s,
                breath = 0f,
                shadow = 1f,
            };
            return p;
        }
    }
}
