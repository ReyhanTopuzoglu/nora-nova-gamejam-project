using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>
    /// Aşama 4: bekleme. Kanatlar kapalı; nefes, küçük baş hareketleri ve kuyrukta çok hafif dalgalanma.
    /// Süresiz döner; sahne burada bitebilir ya da sonraki bir durum (ör. mektup / kalkış) eklenebilir.
    /// </summary>
    public class BirdIdleStep : BirdStep
    {
        public Transform landing;
        public int seed = 3;
        public override bool Grounded(float t) => true;

        public override BirdPose Evaluate(float t, BirdPose from)
        {
            var rest = BirdRest.Perched(landing ? (Vector2)landing.position : from.position);
            var p = BirdPose.Lerp(from, rest, BirdEase.Smoother(t / 0.9f));
            // seyrek, birbirinden farklı küçük baş hareketleri (5,5 sn'lik döngüde 3 olay)
            float cyc = 5.5f, lt = Mathf.Repeat(t, cyc); int n = Mathf.FloorToInt(t / cyc);
            float head = 0f;
            for (int i = 0; i < 3; i++)
            {
                float at = 0.6f + i * 1.7f + BirdEase.Hash(seed + n, i) * 0.6f;
                float amp = (BirdEase.Hash(seed + n, i + 10) - 0.5f) * 18f;
                float len = 0.5f + 0.5f * BirdEase.Hash(seed + n, i + 20);
                head += amp * BirdEase.Smooth(BirdEase.Win(lt, at, at + 0.18f)) * (1f - BirdEase.Smooth(BirdEase.Win(lt, at + len, at + len + 0.35f)));
            }
            float w = BirdEase.Smooth(t / 0.9f);
            p.headAngle += head * w + 1.5f * Mathf.Sin(t * 0.9f);
            p.breath = 0.5f + 0.5f * Mathf.Sin(t * 2.3f);
            p.bodyAngle += 0.6f * Mathf.Sin(t * 0.7f) * w;
            p.tailSway = Mathf.Lerp(from.tailSway, 0.03f, w);
            p.tailPhase = from.tailPhase + t * 1.6f;
            p.tasselAngle = from.tasselAngle * (1f - w) + 2.5f * Mathf.Sin(t * 1.1f) * w;
            return p;
        }
    }
}
