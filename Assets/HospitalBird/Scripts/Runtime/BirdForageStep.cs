using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>
    /// Aşama 3: yiyecek arama ve gagalama. Baş sağa-sola döner, pervazı inceler, 3-5 kez gagalar.
    /// Her gagalama farklı açı, hız ve duraklamayla üretilir (tohum değeriyle tekrar edilebilir).
    /// </summary>
    public class BirdForageStep : BirdStep
    {
        public Transform landing;
        [Range(3, 5)] public int pecks = 4;
        public int seed = 7;
        [Tooltip("Gagalanacak küçük taneler (isteğe bağlı). Her gagalamada biri kaybolur.")]
        public SpriteRenderer[] crumbs;
        public override bool Grounded(float t) => true;

        struct Peck { public float start, down, hold, up, lean, head, reach, nod; public bool doubleTap; }
        Peck[] plan;
        float planFor = -1f; int planSeed, planCount;

        /// <summary>Gagalamaların zaman planı. Her gagalamanın temas anı ContactTime ile alınır.</summary>
        void Awake() => Plan();
        void OnValidate() { planFor = -1f; }

        public void Plan()
        {
            if (plan != null && planFor == duration && planSeed == seed && planCount == pecks) return;
            planFor = duration; planSeed = seed; planCount = pecks;
            plan = new Peck[pecks];
            // ilk 1,6 sn çevreye bakma; gagalamalar arasında arama bakışları
            float t = 1.7f;
            for (int i = 0; i < pecks; i++)
            {
                float r = BirdEase.Hash(seed, i * 7 + 1), r2 = BirdEase.Hash(seed, i * 7 + 2), r3 = BirdEase.Hash(seed, i * 7 + 3);
                var k = new Peck
                {
                    start = t,
                    down = 0.15f + 0.06f * r,
                    hold = 0.05f + 0.06f * r2,
                    up = 0.24f + 0.10f * r3,
                    lean = -21f - 5f * r2,
                    head = -52f - 10f * r,
                    reach = 0.20f + 0.05f * r3,
                    nod = (r - 0.5f) * 8f,
                    doubleTap = i == 1 || (i > 2 && r2 > 0.6f),
                };
                plan[i] = k;
                float len = k.down + k.hold + k.up + (k.doubleTap ? 0.28f : 0f);
                t += len + 0.55f + 0.9f * BirdEase.Hash(seed, i * 7 + 4);
            }
            duration = Mathf.Max(duration, t + 0.6f);
        }

        public float ContactTime(int i) { Plan(); var k = plan[i]; return k.start + k.down; }
        public int PeckCount => pecks;

        public override BirdPose Evaluate(float t, BirdPose from)
        {
            Plan();
            var rest = BirdRest.Perched(landing ? (Vector2)landing.position : from.position);
            var p = BirdPose.Lerp(from, rest, BirdEase.Smooth(t / 0.4f));

            // arama: başı sağa-sola çevirme (profilde baş açısı ve boyun kayması), gövdenin küçük ağırlık aktarımı
            float look = 0f, lookNeck = 0f;
            look += 10f * BirdEase.Bump(t, 0.2f, 0.95f);          // yukarı-ileri bakış
            look += -14f * BirdEase.Bump(t, 0.9f, 1.6f);          // aşağı pervaza bakış
            lookNeck += 0.03f * BirdEase.Bump(t, 0.2f, 0.95f);
            for (int i = 0; i < pecks - 1; i++)
            {
                float gapStart = plan[i].start + plan[i].down + plan[i].hold + plan[i].up + (plan[i].doubleTap ? 0.28f : 0f);
                float gapEnd = plan[i + 1].start;
                float dir = BirdEase.Hash(seed, i * 11 + 9) > 0.5f ? 1f : -1f;
                look += dir * 9f * BirdEase.Bump(t, gapStart + 0.05f, gapEnd - 0.05f);
            }

            float lean = 0f, head = 0f, crouch = 0f; Vector2 neck = Vector2.zero; float tassel = 0f, tailLift = 0f;
            for (int i = 0; i < pecks; i++)
            {
                var k = plan[i];
                float lt = t - k.start;
                float total = k.down + k.hold + k.up + (k.doubleTap ? 0.28f : 0f);
                if (lt < -0.3f || lt > total + 0.8f) { tassel += 10f * BirdEase.Ring(lt - total, 1.6f, 3.2f) * (lt > total ? 1 : 0); continue; }
                // hazırlık: hafif geri çekilip bakış (anticipation)
                float prep = BirdEase.Bump(lt, -0.3f, 0.02f);
                float w;
                if (lt < k.down) w = BirdEase.InCubic(BirdEase.Win(lt, 0f, k.down)) * 0.35f + BirdEase.Smooth(BirdEase.Win(lt, 0f, k.down)) * 0.65f;
                else if (lt < k.down + k.hold) w = 1f;
                else if (k.doubleTap && lt < k.down + k.hold + 0.28f)
                {
                    float d = BirdEase.Win(lt, k.down + k.hold, k.down + k.hold + 0.28f);
                    w = 1f - 0.28f * Mathf.Sin(d * Mathf.PI);   // ikinci küçük vuruş
                }
                else w = 1f - BirdEase.OutCubic(BirdEase.Win(lt, total - k.up, total));
                lean += k.lean * w + 3f * prep;
                head += k.head * w + 6f * prep + k.nod * w;
                neck += new Vector2(k.reach, -0.30f) * w;
                crouch += 0.55f * w;
                tailLift += -0.18f * w;     // öne eğilince kuyruk dengeler
                tassel += 22f * w + 9f * BirdEase.Ring(lt - k.down, 1.8f, 3.5f);
            }

            p.bodyAngle += lean + 1.2f * Mathf.Sin(t * 1.3f);
            p.headAngle += head + look * (1f - BirdEase.C01(-lean / 20f));
            p.neckOffset += neck + new Vector2(lookNeck, 0f);
            p.crouch = Mathf.Clamp01(p.crouch + crouch);
            p.tailBend += tailLift;
            p.tailSway = 0.035f;
            p.tailPhase = from.tailPhase + t * 3.2f;
            p.tasselAngle = tassel;
            p.breath = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);

            if (crumbs != null)
                for (int i = 0; i < crumbs.Length; i++)
                    if (crumbs[i])
                    {
                        float ct = i < pecks ? ContactTime(i) + plan[i].hold * 0.5f : 1e9f;
                        var c = crumbs[i].color; c.a = t < ct ? 1f : 0f; crumbs[i].color = c;
                    }
            return p;
        }
    }
}
