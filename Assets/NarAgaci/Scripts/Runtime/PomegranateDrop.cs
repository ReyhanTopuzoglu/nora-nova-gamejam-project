using UnityEngine;
using UnityEngine.Events;

namespace NarAgaci
{
    /// <summary>
    /// Tek bir narın dalında sallanıp kopması, düşmesi, sekip yuvarlanması ve ağacın dibinde durması.
    /// Bu bileşen narın kendisindedir; ebeveyni (Hanger) sapın dala bağlandığı noktadır ve sallanma onun etrafında olur.
    /// Rüzgârdan bağımsızdır: NarWindController yoksa ya da kapalıysa da çalışır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class PomegranateDrop : MonoBehaviour
    {
        public enum State { Hanging, Wobbling, Falling, Rolling, Resting }

        [Header("Zamanlama")]
        [Tooltip("Sahne başlayınca zamanlayıcı kendiliğinden çalışsın.")]
        public bool playOnStart = true;
        [Tooltip("Başlangıçtan kaç saniye sonra nar sallanmaya başlasın.")]
        [Min(0f)] public float fallDelay = 5f;
        [Tooltip("Narın daldan kopmadan önce kaç saniye sallanacağı.")]
        [Min(0.2f)] public float wobbleDuration = 2.6f;

        [Header("Kopmadan önceki sallanma")]
        [Tooltip("Sallanmanın başlangıç açısı (derece).")]
        [Range(0f, 5f)] public float wobbleStartAngle = 0.8f;
        [Tooltip("Kopmadan hemen önceki en büyük açı (derece).")]
        [Range(0f, 15f)] public float wobbleMaxAngle = 6.5f;
        [Tooltip("Sarkaç gibi sallanma sıklığı (saniyede gidip gelme).")]
        [Range(0.3f, 3f)] public float wobbleFrequency = 1.1f;

        [Header("Rüzgârla hafif salınım (asılıyken)")]
        [Tooltip("İsteğe bağlı. Boşsa nar rüzgârla salınmaz, düşüş yine çalışır.")]
        public NarWindController wind;
        [Range(0f, 4f)] public float windSwayAngle = 1.1f;

        [Header("Fizik")]
        [Tooltip("Yerçekimi çarpanı (resim ölçeğinde gerçekçi düşüş hızı için ~2).")]
        [Range(0.2f, 5f)] public float gravityScale = 2.2f;
        [Tooltip("Sekme miktarı. 0 = hiç sekmez, 0.25 = hafif sekme.")]
        [Range(0f, 0.8f)] public float bounciness = 0.24f;
        [Range(0f, 1f)] public float friction = 0.65f;
        [Min(0.01f)] public float mass = 0.3f;
        [Tooltip("Koptuğu anda sallanmaya eklenen hız (birim/sn). X > 0 sağa doğru.")]
        public Vector2 releaseVelocity = new Vector2(0.5f, 0f);
        [Tooltip("Koptuğu anda dönme hızı (derece/sn).")]
        public float releaseSpin = -35f;
        [Tooltip("Yere değdikten sonraki yuvarlanma sönümü: büyüdükçe daha çabuk durur.")]
        [Range(0f, 5f)] public float rollingAngularDamping = 2.4f;
        [Range(0f, 5f)] public float rollingLinearDamping = 1.5f;
        [Tooltip("Bu hızın altında 'durdu' sayılır.")]
        public float settleSpeed = 0.08f;
        [Tooltip("Durgun kalması gereken süre (sn), sonra animasyon tamamlanır.")]
        public float settleTime = 0.5f;

        [Header("Gölge ve zemin")]
        public Collider2D ground;
        public SpriteRenderer shadow;
        [Range(0f, 1f)] public float shadowMaxAlpha = 0.32f;
        [Tooltip("Gölgenin görünmeye başladığı yükseklik (birim).")]
        public float shadowFadeHeight = 2.2f;

        [Header("Olaylar")]
        public UnityEvent onDetached, onLanded, onFinished;

        public State CurrentState => state;
        public float Clock => clock;

        [SerializeField, HideInInspector] State state;
        Rigidbody2D rb;
        CircleCollider2D col;
        Transform hanger;
        Vector3 startLocalPos;
        Quaternion startLocalRot;
        float clock, settleClock, landedAt, prevAngle;
        Vector3 prevPos;
        bool running;
        PhysicsMaterial2D mat;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<CircleCollider2D>();
            hanger = transform.parent;
            startLocalPos = transform.localPosition;
            startLocalRot = transform.localRotation;
            mat = new PhysicsMaterial2D("NarFruit (runtime)");
            ResetFruit();
            running = playOnStart;
        }

        /// <summary>Narı dalına geri asar ve zamanlayıcıyı sıfırlar.</summary>
        [ContextMenu("Narı sıfırla")]
        public void ResetFruit()
        {
            if (!rb) return;
            if (hanger && transform.parent != hanger) transform.SetParent(hanger, false);
            transform.localPosition = startLocalPos;
            transform.localRotation = startLocalRot;
            if (hanger) hanger.localRotation = Quaternion.identity;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f;
            state = State.Hanging; clock = 0f; settleClock = 0f; prevAngle = 0f;
            prevPos = transform.position;
            running = true;
            UpdateShadow();
        }

        /// <summary>Beklemeyi atlar, sallanma hemen başlar.</summary>
        [ContextMenu("Narı şimdi düşür")]
        public void DropNow()
        {
            if (state != State.Hanging) return;
            clock = Mathf.Max(clock, fallDelay); running = true;
        }

        void Update()
        {
            if (state == State.Hanging || state == State.Wobbling)
            {
                if (running) clock += Time.deltaTime;
                float sway = WindSway();
                float angle = sway;
                if (clock >= fallDelay)
                {
                    if (state == State.Hanging) state = State.Wobbling;
                    float w = clock - fallDelay, u = w / wobbleDuration;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u));
                    float amp = Mathf.Lerp(wobbleStartAngle, wobbleMaxAngle, k);
                    angle += amp * Mathf.Sin(2f * Mathf.PI * wobbleFrequency * w);
                    // Sarkacın orta noktadan sağa geçtiği anda kopar: en hızlı ve en doğal an.
                    bool crossing = prevAngle < 0f && angle >= 0f;
                    if ((u >= 1f && crossing) || u >= 1.8f)
                    {
                        SetHangerAngle(angle);
                        Detach();
                        prevAngle = angle;
                        return;
                    }
                }
                prevPos = transform.position;
                SetHangerAngle(angle);
                prevAngle = angle;
            }
        }

        void LateUpdate() => UpdateShadow();

        float WindSway()
        {
            if (!wind || !wind.isActiveAndEnabled) return 0f;
            float t = wind.WindTime;
            return wind.CurrentStrength * windSwayAngle * (Mathf.Sin(t * 1.7f + 0.6f) * 0.7f + Mathf.Sin(t * 3.1f + 2f) * 0.3f);
        }

        void SetHangerAngle(float deg) { if (hanger) hanger.localRotation = Quaternion.Euler(0f, 0f, deg); }

        void Detach()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector2 swingVel = (transform.position - prevPos) / dt;
            transform.SetParent(hanger ? hanger.parent : null, true);
            mat.bounciness = bounciness; mat.friction = friction;
            col.sharedMaterial = mat;
            if (ground) ground.sharedMaterial = mat;
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = gravityScale;
            rb.mass = mass;
            rb.linearDamping = 0.02f; rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearVelocity = swingVel + releaseVelocity;
            rb.angularVelocity = releaseSpin;
            state = State.Falling;
            onDetached?.Invoke();
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (state != State.Falling) return;
            state = State.Rolling; landedAt = Time.time; settleClock = 0f;
            rb.linearDamping = rollingLinearDamping;
            rb.angularDamping = rollingAngularDamping;
            onLanded?.Invoke();
        }

        void FixedUpdate()
        {
            if (state != State.Rolling) return;
            bool still = rb.linearVelocity.magnitude < settleSpeed && Mathf.Abs(rb.angularVelocity) < 8f;
            settleClock = still ? settleClock + Time.fixedDeltaTime : 0f;
            if (settleClock >= settleTime || Time.time - landedAt > 12f) Rest();
        }

        void Rest()
        {
            rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            state = State.Resting;
            onFinished?.Invoke();
        }

        void UpdateShadow()
        {
            if (!shadow) return;
            Vector2 p = transform.position;
            float gy = GroundY(p.x, p.y);
            float h = Mathf.Max(0f, p.y - col.radius * transform.lossyScale.y - gy);
            float k = 1f - Mathf.SmoothStep(0f, 1f, h / Mathf.Max(0.01f, shadowFadeHeight));
            var c = shadow.color; c.a = shadowMaxAlpha * k; shadow.color = c;
            shadow.transform.position = new Vector3(p.x + 0.02f, gy + 0.025f, shadow.transform.position.z);
            float s = Mathf.Lerp(0.55f, 1f, k);
            shadow.transform.localScale = new Vector3(s, s, 1f);
        }

        float GroundY(float x, float fromY)
        {
            if (ground is EdgeCollider2D e && e.pointCount > 1)
            {
                var pts = e.points; var tr = e.transform;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector2 a = tr.TransformPoint(pts[i]), b = tr.TransformPoint(pts[i + 1]);
                    if (x >= a.x && x <= b.x) return Mathf.Lerp(a.y, b.y, (x - a.x) / Mathf.Max(1e-4f, b.x - a.x));
                }
                Vector2 f = tr.TransformPoint(pts[0]), l = tr.TransformPoint(pts[pts.Length - 1]);
                return x < f.x ? f.y : l.y;
            }
            return fromY - 3f;
        }
    }
}
