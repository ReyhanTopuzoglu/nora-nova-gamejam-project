using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Konmanın son bölümü: kanatlar kontrollü kapanır, tüyler üst üste toplanır, kuyruk ve püskül ikincil hareket yapar.</summary>
    public class BirdWingFoldStep : BirdStep
    {
        public Transform landing;
        public override bool Grounded(float t) => true;

        public override BirdPose Evaluate(float t, BirdPose from)
        {
            float x = BirdEase.C01(t / duration);
            var rest = BirdRest.Perched(landing ? (Vector2)landing.position : from.position);
            var p = BirdPose.Lerp(from, rest, BirdEase.Smoother(x));
            // kanat: önce hafifçe yukarı toplanır, sonra gövdenin üstüne yatar; tüyler üst üste kayar
            float lift = BirdEase.Bump(x, 0f, 0.45f);
            p.wingAngle = Mathf.Lerp(from.wingAngle, 71f, BirdEase.Smoother(BirdEase.Win(x, 0.1f, 0.8f))) - 16f * lift;
            p.wingFan = Mathf.Lerp(from.wingFan, -1.5f, BirdEase.Smooth(BirdEase.Win(x, 0.05f, 0.75f)));
            p.wingReach = Mathf.Lerp(from.wingReach, 0.58f, BirdEase.Smooth(BirdEase.Win(x, 0.15f, 0.85f)));
            p.wingLag = Mathf.Lerp(from.wingLag, 0f, x) + 7f * BirdEase.Bump(x, 0.2f, 0.7f);
            // açık kanat, gövdeye çizili kapalı kanadın üstüne oturunca yavaşça ona devreder
            p.wingOpen = 1f - BirdEase.Smooth(BirdEase.Win(x, 0.68f, 1f));
            // tüy kabartma/silkinme: küçük gövde titreşimi
            float ruffle = BirdEase.Bump(x, 0.55f, 0.95f);
            p.bodyAngle += 1.6f * Mathf.Sin(t * 31f) * ruffle;
            p.breath = 0.6f * ruffle;
            p.tailSway = 0.03f + 0.10f * BirdEase.Bump(x, 0.5f, 1f);
            p.tailPhase = from.tailPhase + t * 6f;
            p.tasselAngle = Mathf.Lerp(from.tasselAngle, 0f, x) + 6f * BirdEase.Ring(t - duration * 0.55f, 1.4f, 3f);
            return p;
        }
    }
}
