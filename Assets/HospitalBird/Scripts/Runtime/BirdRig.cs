using System;
using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>
    /// Kuşun bir anlık pozu. Adımlar (BirdStep) bu değerleri üretir, BirdRig bunları kemiklere uygular.
    /// Açılar derece; pozitif açı saat yönünün tersi (kuş sağa bakıyor: pozitif gövde açısı = başı kaldırmak).
    /// </summary>
    [Serializable]
    public struct BirdPose
    {
        [Tooltip("Kuşun ayak noktasının dünya konumu.")] public Vector2 position;
        [Tooltip("Gövdenin ayak noktası etrafındaki eğimi (derece). Negatif: öne eğilir.")] public float bodyAngle;
        [Tooltip("Çömelme 0..1: bacaklar kısalır, gövde alçalır.")] public float crouch;
        [Tooltip("Boynun gövdeye göre öne/aşağı uzaması (gövde birimi).")] public Vector2 neckOffset;
        [Tooltip("Başın boyna göre açısı (derece). Negatif: gaga aşağı.")] public float headAngle;
        [Tooltip("Açık kanadın görünürlüğü 0..1 (0: kanat kapalı, gövdedeki çizili kanat görünür).")] public float wingOpen;
        [Tooltip("Kanadın ana açısı (derece, dinlenme yönüne göre).")] public float wingAngle;
        [Tooltip("Tüylerin yelpaze açıklığı (derece, dilim başına).")] public float wingFan;
        [Tooltip("Kanat çırpmadaki dalga: uç tüylerin ana açıdan gecikmesi (derece).")] public float wingLag;
        [Tooltip("Kanadın boyu (perspektif kısalması) 0..1.")] public float wingReach;
        [Tooltip("Bacakların toplanması 0..1 (uçuşta 1).")] public float legTuck;
        [Tooltip("Bacakların öne uzanması 0..1 (konmadan önce).")] public float legReach;
        [Tooltip("Kuyruk bükülmesi (radyan, uçta). Negatif: kuyruk geriye/yukarı kalkar.")] public float tailBend;
        [Tooltip("Kuyruk dalgalanma genliği (radyan).")] public float tailSway;
        public float tailPhase;
        [Tooltip("Kolye püskülünün açısı (derece).")] public float tasselAngle;
        [Tooltip("Nefes 0..1 arası küçük göğüs genişlemesi.")] public float breath;
        [Tooltip("Pervaz gölgesinin görünürlüğü 0..1.")] public float shadow;

        public static BirdPose Lerp(BirdPose a, BirdPose b, float t)
        {
            BirdPose p;
            p.position = Vector2.LerpUnclamped(a.position, b.position, t);
            p.bodyAngle = Mathf.LerpUnclamped(a.bodyAngle, b.bodyAngle, t);
            p.crouch = Mathf.LerpUnclamped(a.crouch, b.crouch, t);
            p.neckOffset = Vector2.LerpUnclamped(a.neckOffset, b.neckOffset, t);
            p.headAngle = Mathf.LerpUnclamped(a.headAngle, b.headAngle, t);
            p.wingOpen = Mathf.LerpUnclamped(a.wingOpen, b.wingOpen, t);
            p.wingAngle = Mathf.LerpUnclamped(a.wingAngle, b.wingAngle, t);
            p.wingFan = Mathf.LerpUnclamped(a.wingFan, b.wingFan, t);
            p.wingLag = Mathf.LerpUnclamped(a.wingLag, b.wingLag, t);
            p.wingReach = Mathf.LerpUnclamped(a.wingReach, b.wingReach, t);
            p.legTuck = Mathf.LerpUnclamped(a.legTuck, b.legTuck, t);
            p.legReach = Mathf.LerpUnclamped(a.legReach, b.legReach, t);
            p.tailBend = Mathf.LerpUnclamped(a.tailBend, b.tailBend, t);
            p.tailSway = Mathf.LerpUnclamped(a.tailSway, b.tailSway, t);
            p.tailPhase = Mathf.LerpUnclamped(a.tailPhase, b.tailPhase, t);
            p.tasselAngle = Mathf.LerpUnclamped(a.tasselAngle, b.tasselAngle, t);
            p.breath = Mathf.LerpUnclamped(a.breath, b.breath, t);
            p.shadow = Mathf.LerpUnclamped(a.shadow, b.shadow, t);
            return p;
        }
    }

    /// <summary>
    /// Kesilmiş (cut-out) 2.5D kuş iskeleti. Referans tasarımdan çıkarılan parçaları BirdPose'a göre yerleştirir.
    /// Açık kanat omuzdan açısal tüy dilimlerinden oluşur; her dilim kendi açısı ve gecikmesiyle döner,
    /// böylece kanat çırparken tüyler birbirine yapışık tek bir yüzey gibi görünmez.
    /// </summary>
    [ExecuteAlways]
    public class BirdRig : MonoBehaviour
    {
        [Header("Kemikler")]
        public Transform visual;          // ayak noktası
        public Transform body;            // gövde dönüş ekseni (ayak)
        public Transform neck;            // baş ekseni
        public Transform tassel;
        public Transform wingNear, wingFar;
        public Transform[] wingNearSlices, wingFarSlices;
        public Transform legNear, legFar;
        public SpriteRenderer bodyRenderer;
        public SpriteRenderer[] wingNearRenderers, wingFarRenderers;
        public SpriteRenderer shadow;
        public Transform beakTip;
        public Transform neckFill;

        [Header("Dinlenme değerleri (gövde yerel birimi)")]
        public Vector2 neckRest;
        public Vector2 legNearRest, legFarRest;
        public float[] sliceRestAngles;   // her dilimin omuzdan orta açısı (derece), referans çizimde
        [Tooltip("Açık kanadın dinlenme yönü (derece): referans çizimdeki kanat ucu doğrultusu.")]
        public float wingRestDir = 146f;
        public Vector2 shadowOffset;

        [Header("Kuyruk gölgelendiricisi")]
        public Vector2 tailRootUV = new Vector2(0.57f, 0.52f);
        public Vector2 tailDirUV = new Vector2(-0.4f, -0.9f);
        public float tailLengthPx = 520f;

        public BirdPose pose;
        MaterialPropertyBlock mpb;
        static readonly int RootId = Shader.PropertyToID("_BendRoot"), DirId = Shader.PropertyToID("_BendDir"),
            LenId = Shader.PropertyToID("_BendLen"), BendId = Shader.PropertyToID("_Bend"),
            SwayId = Shader.PropertyToID("_Sway"), PhaseId = Shader.PropertyToID("_SwayPhase");

        /// <summary>Ayak tabanlarının dünya konumları (pervaz teması testleri için).</summary>
        public Vector2 SoleNear { get; private set; }
        public Vector2 SoleFar { get; private set; }
        [Tooltip("Bacak sprite'ında kalçadan tabana yerel vektör (bacak dönmeden).")]
        public Vector2 hipToSole = new Vector2(0.007f, -0.346f);

        void LateUpdate() { Apply(pose); }

        public void Apply(BirdPose p)
        {
            pose = p;
            if (!visual || !body) return;
            visual.position = new Vector3(p.position.x, p.position.y, visual.position.z);

            // Çömelme: gövde ayak noktasından aşağı iner, bacaklar dikeyde kısalır (diz bükülmesi gibi).
            // Gövde kalça ekseninde döner (bacaklar yerinde kalır); çömelmede kalça alçalır.
            float crouchDrop = 0.07f * p.crouch;
            Vector2 hipMid = (legNearRest + legFarRest) * 0.5f;
            var rot = Quaternion.Euler(0, 0, p.bodyAngle);
            Vector2 rotatedHip = rot * hipMid;
            body.localPosition = (Vector3)(hipMid - rotatedHip) + new Vector3(0f, -crouchDrop, 0f);
            body.localRotation = rot;
            float breathe = 1f + 0.012f * p.breath;
            if (bodyRenderer) bodyRenderer.transform.localScale = new Vector3(1f + 0.004f * p.breath, breathe, 1f);

            if (neck)
            {
                neck.localPosition = neckRest + p.neckOffset;
                neck.localRotation = Quaternion.Euler(0, 0, p.headAngle);
            }
            if (neckFill)
            {
                // boyun dolgusu başla gövde arasında kalır; baş uzanınca dikiş boşluğu görünmez
                neckFill.localPosition = neckRest + p.neckOffset * 0.55f;
                neckFill.localRotation = Quaternion.Euler(0, 0, p.headAngle * 0.45f);
                float stretch = 1f + p.neckOffset.magnitude * 1.2f;
                neckFill.localScale = new Vector3(stretch, stretch, 1f);
            }
            if (tassel) tassel.localRotation = Quaternion.Euler(0, 0, p.tasselAngle - p.bodyAngle * 0.85f);

            ApplyLeg(legNear, legNearRest, p, false);
            ApplyLeg(legFar, legFarRest, p, true);
            ApplyWing(wingNear, wingNearSlices, wingNearRenderers, p, 1f, 0f);
            ApplyWing(wingFar, wingFarSlices, wingFarRenderers, p, 0.86f, -6f);

            if (bodyRenderer)
            {
                mpb ??= new MaterialPropertyBlock();
                bodyRenderer.GetPropertyBlock(mpb);
                mpb.SetVector(RootId, tailRootUV);
                mpb.SetVector(DirId, tailDirUV.normalized);
                mpb.SetFloat(LenId, tailLengthPx);
                mpb.SetFloat(BendId, p.tailBend);
                mpb.SetFloat(SwayId, p.tailSway);
                mpb.SetFloat(PhaseId, p.tailPhase);
                bodyRenderer.SetPropertyBlock(mpb);
            }

            if (shadow)
            {
                // Gölge pervazda kalır; kuş yükseldikçe büyür ve solar.
                float h = Mathf.Max(0f, p.position.y - transform.position.y);
                shadow.transform.position = (Vector2)transform.position + shadowOffset + new Vector2(p.position.x - transform.position.x, 0f);
                float s = 1f + h * 0.35f;
                shadow.transform.localScale = new Vector3(s, s * 0.8f, 1f);
                var c = shadow.color; c.a = p.shadow * Mathf.Clamp01(1f - h * 0.55f) * 0.55f; shadow.color = c;
            }
        }

        void ApplyLeg(Transform leg, Vector2 rest, BirdPose p, bool far)
        {
            if (!leg) return;
            // Uçuşta bacaklar geriye katlanır ve kısalır; konmadan önce öne uzanır.
            // Yerdeyken bacak dünyada dik durur ve boyu kalçadan pervaz yüzeyine kadar uzanacak şekilde ayarlanır.
            float tuckAngle = Mathf.Lerp(0f, 62f, p.legTuck) * (far ? 1.08f : 1f);
            float reachAngle = -24f * p.legReach;
            float ground = 1f - Mathf.Clamp01(p.legTuck + p.legReach);
            leg.localPosition = rest;
            leg.localRotation = Quaternion.Euler(0, 0, tuckAngle + reachAngle - p.bodyAngle * ground);
            float airScale = Mathf.Lerp(1f, 0.55f, p.legTuck);
            float sy = airScale;
            if (ground > 0f)
            {
                leg.localScale = Vector3.one;
                float hipY = leg.position.y;
                float len = Mathf.Abs(hipToSole.y) * leg.lossyScale.y;
                float need = (hipY - transform.position.y) / Mathf.Max(1e-4f, len);
                sy = Mathf.Lerp(airScale, need, ground);
            }
            leg.localScale = new Vector3(1f, sy, 1f);
            Vector2 sole = leg.TransformPoint(hipToSole);
            if (far) SoleFar = sole; else SoleNear = sole;
        }

        void ApplyWing(Transform wing, Transform[] slices, SpriteRenderer[] rs, BirdPose p, float scale, float angleOffset)
        {
            if (!wing || slices == null) return;
            bool show = p.wingOpen > 0.001f;
            wing.gameObject.SetActive(show);
            if (!show) return;
            float reach = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(p.wingReach));
            wing.localScale = new Vector3(scale * reach, scale * Mathf.Lerp(0.8f, 1f, p.wingReach), 1f);
            wing.localRotation = Quaternion.Euler(0, 0, p.wingAngle + angleOffset);
            int n = slices.Length;
            for (int i = 0; i < n; i++)
            {
                if (!slices[i]) continue;
                float k = n > 1 ? i / (float)(n - 1) : 0f;          // 0 iç (gövdeye yakın), 1 uç
                float rest = sliceRestAngles != null && i < sliceRestAngles.Length ? sliceRestAngles[i] : wingRestDir;
                float spread = (rest - wingRestDir);                     // referanstaki yelpaze
                // yelpaze: fan > 0 tüyleri birbirinden ayırır, fan < 0 üst üste toplar (kanat katlanırken)
                float fan = spread * (p.wingFan / 10f);
                float lag = p.wingLag * k * k;
                slices[i].localRotation = Quaternion.Euler(0, 0, fan + lag);
                if (rs != null && i < rs.Length && rs[i])
                {
                    var c = rs[i].color; c.a = Mathf.Clamp01(p.wingOpen); rs[i].color = c;
                }
            }
        }
    }
}
