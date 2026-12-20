using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Aşama 2: pervaza konma. Frenleme kanat çırpışları, bacaklar öne, temas, dengelenme.</summary>
    public class BirdLandingStep : BirdStep
    {
        public Transform landing;           // ayakların basacağı nokta (pervaz yüzeyi)
        [Range(0.5f, 0.95f)] public float touchdown = 0.62f;
        public BirdFlightStep flight;       // uçuşun kanat fazını devam ettirmek için

        public override bool Grounded(float t) => t / duration >= touchdown;

        public override BirdPose Evaluate(float t, BirdPose from)
        {
            float x = BirdEase.C01(t / duration);
            Vector2 target = landing ? (Vector2)landing.position : from.position;
            float a = BirdEase.Win(x, 0f, touchdown);           // yaklaşma
            float b = BirdEase.Win(x, touchdown, 1f);           // temas sonrası
            float ph0 = flight ? flight.Phase(flight.duration) : 0f;
            // frenleme: iki geniş, öne doğru kanat çırpışı; temasa doğru yavaşlar
            float ph = ph0 + (a * 2.15f) * 6.2832f;
            float s = Mathf.Sin(ph), c = Mathf.Cos(ph);

            // konum: hafif aşağı kavis, hız sıfıra iner
            float e = 1f - Mathf.Pow(1f - a, 2.6f);
            Vector2 mid = Vector2.Lerp(from.position, target, 0.6f) + new Vector2(0f, 0.18f);
            Vector2 pos = a < 1f ? BirdEase.Bezier(from.position, Vector2.Lerp(from.position, mid, 0.7f), mid, target, e) : target;

            var p = new BirdPose();
            p.position = pos;
            // havada: gövde dikleşir (flare), temasta öne doğru dengelenir, sonra yerine oturur
            float flare = BirdEase.Smooth(a / 0.85f);
            float settle = 1f - BirdEase.OutCubic(b);
            float lean = BirdEase.Ring(b * duration * (1f - touchdown) * 0f + (x - touchdown) * duration, 1.1f, 4.2f);
            p.bodyAngle = Mathf.Lerp(from.bodyAngle, 14f, flare) * (1f - BirdEase.Smooth(b * 2.2f))
                          + (x >= touchdown ? (-9f * BirdEase.Bump(b, 0f, 0.55f) + 2.5f * lean) : 0f);
            p.crouch = x >= touchdown ? 0.75f * BirdEase.Bump(b, 0f, 0.6f) : 0f;
            p.neckOffset = Vector2.Lerp(from.neckOffset, new Vector2(-0.01f, 0.01f), flare) * (1f - b);
            p.headAngle = Mathf.Lerp(from.headAngle, -10f, flare) * (1f - BirdEase.Smooth(b * 1.6f)) + (x >= touchdown ? 5f * lean : 0f);
            // kanatlar: havada frenleme vuruşları, temasta yarı açık dengede
            float brake = 1f - BirdEase.Smooth(b * 1.4f);
            float airWing = 18f + 52f * s;
            float groundWing = Mathf.Lerp(10f + 18f * Mathf.Sin(b * 9f) * (1f - b), 40f, BirdEase.Smooth(b));
            p.wingOpen = 1f;
            p.wingAngle = x < touchdown ? airWing : groundWing;
            p.wingFan = x < touchdown ? 11f + 1.5f * c : Mathf.Lerp(12f, 7f, b);
            p.wingLag = x < touchdown ? -8f * c : -6f * (1f - b);
            p.wingReach = x < touchdown ? 0.9f + 0.1f * s : Mathf.Lerp(0.95f, 0.82f, b);
            // bacaklar: yaklaşırken öne uzanır, temasta yere basar
            p.legTuck = x < touchdown ? Mathf.Lerp(from.legTuck, 0f, BirdEase.Smooth(a / 0.55f)) : 0f;
            p.legReach = x < touchdown ? BirdEase.Smooth((a - 0.2f) / 0.4f) * (1f - BirdEase.Smooth((a - 0.78f) / 0.22f)) : 0f;
            // kuyruk frenlerken aşağı açılır, temasta sallanır
            p.tailBend = Mathf.Lerp(from.tailBend, -0.12f, flare) * (1f - b) + Mathf.Lerp(-0.12f, -0.32f, BirdEase.Smooth(b)) * b;
            p.tailSway = 0.05f + (x >= touchdown ? 0.16f * Mathf.Exp(-(x - touchdown) * duration * 2.2f) : 0f);
            p.tailPhase = from.tailPhase + t * 7.5f;
            p.tasselAngle = x < touchdown ? Mathf.Lerp(from.tasselAngle, 10f, flare) : 10f * (1f - b) + 14f * BirdEase.Ring((x - touchdown) * duration, 1.3f, 2.4f);
            p.breath = 0f;
            p.shadow = 1f;
            return p;
        }
    }
}
