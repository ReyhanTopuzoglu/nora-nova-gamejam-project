using UnityEngine;

namespace DilekAgaci
{
    /// <summary>
    /// Dalından kurtulup izleyiciye süzülen kurdele. Gerçek bir 3B mesh'tir: uçuş yolu sahnenin derinliğinde ilerler,
    /// büyümesi kameranın perspektifinden gelir. Uç öne geçer, gövde yolu izler, üst kısım fiyonktan en son sıyrılır.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class AgacAnaKurdele : MonoBehaviour
    {
        [Header("Zaman (saniye)")]
        [Tooltip("Esintinin kurdeleyi daha güçlü savurmaya başladığı an.")] public float savrulma = 3.2f;
        [Tooltip("Kurdelenin dalından kurtulduğu an.")] public float kurtulma = 4.4f;
        [Tooltip("Kurtulduktan sonra kameraya gelip merceğin önünden geçme süresi.")] public float ucusSuresi = 7.4f;
        [Tooltip("Uçuşun zamana dağılımı (0-1).")] public AnimationCurve ilerleme = AnimationCurve.Linear(0, 0, 1, 1);

        [Header("Uçuş yolu: ekran X, ekran Y (0-1, sol alt 0), kameraya uzaklık")]
        public Vector3[] yol =
        {
            new Vector3(.625f,.40f,16.2f), new Vector3(.735f,.38f,14.6f), new Vector3(.82f,.54f,12.8f), new Vector3(.73f,.73f,11f),
            new Vector3(.52f,.74f,9.3f), new Vector3(.31f,.60f,7.7f), new Vector3(.25f,.39f,6.2f), new Vector3(.42f,.28f,4.9f),
            new Vector3(.64f,.38f,3.8f), new Vector3(.68f,.58f,2.8f), new Vector3(.51f,.64f,1.9f), new Vector3(.39f,.54f,1.25f), new Vector3(.47f,.47f,.86f),
            new Vector3(.95f,.46f,.70f), new Vector3(2f,.50f,.74f), new Vector3(3.6f,.58f,.85f), new Vector3(5f,.65f,1.05f), new Vector3(7f,.70f,1.3f)   // son dört nokta kadrajın dışında: kurdele merceğin önünden yana süzülür
        };

        [Header("Biçim ve kıvrılma")]
        [Tooltip("Açılmış kurdelenin boyu (birim; 1 birim = görselde 100 piksel).")] public float boy = 3.3f;
        public float genislik = .56f;
        [Range(-3, 3), Tooltip("Uçuş boyunca kendi ekseninde tur sayısı.")] public float donusTuru = 1f;
        [Range(0, 2), Tooltip("Boyu boyunca burulma miktarı.")] public float burulma = .6f;
        [Range(0, 1), Tooltip("Gövdedeki dalganın yüksekliği.")] public float dalga = .2f;
        [Range(0.2f, 3)] public float dalgaHizi = 1f;
        [Range(0, 1), Tooltip("Uçuştaki küçük rastlantısal sapmalar.")] public float rastlanti = .35f;
        [Range(-2, 1.5f), Tooltip("Uçuş bitince üst ucun mercekten ne kadar öteye geçtiği (birim). 1,2: kurdele kadrajdan tamamen çıkar; -2: merceğin önünde kalır.")] public float mercektenSonra = 1.2f;
        public float rastlantiTohumu = 3.7f;
        [Tooltip("Daldayken uçtaki salınım (piksel).")] public float dalGenligi = 9f;

        [Header("Bağlantılar")]
        public Camera kamera;
        public Transform[] kristaller = new Transform[0];
        public int daldaSira = 20, ucustaSira = 60;

        public float Bitis => kurtulma + ucusSuresi;
        public float KameraUzakligi { get; private set; }

        const int N = 120, M = 9, K = 480;
        // kurdelenin referanstaki sol ve sağ kenarı (piksel)
        static readonly float[] sv = { 0, .15f, .35f, .55f, .72f, .80f, .86f, .93f, 1 };
        static readonly Vector2[] sol = { new(950, 342), new(944, 364), new(938, 395), new(933, 430), new(930, 472), new(942, 486), new(958, 497), new(972, 506), new(985, 514) };
        static readonly Vector2[] sag = { new(964, 342), new(970, 364), new(975, 395), new(980, 432), new(984, 476), new(985, 490), new(986, 504), new(987, 511), new(987, 516) };
        static readonly Vector2 Dugum = new(957, 338);
        Mesh mesh; MaterialPropertyBlock blok;
        readonly Vector3[] v = new Vector3[N * M], n = new Vector3[N * M];
        readonly Vector3[] yp = new Vector3[K], yt = new Vector3[K], yn = new Vector3[K]; readonly float[] ys = new float[K];
        readonly Vector3[] orta = new Vector3[N], yari = new Vector3[N];

        static Vector2 Ara(Vector2[] a, float x)
        {
            for (int i = 1; i < sv.Length; i++) if (x <= sv[i]) return Vector2.Lerp(a[i - 1], a[i], (x - sv[i - 1]) / (sv[i] - sv[i - 1]));
            return a[a.Length - 1];
        }
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        float Gurultu(float x, float k) => (Mathf.PerlinNoise(x, rastlantiTohumu + k) - .5f) * 2f;

        void Kur()
        {
            if (mesh) return;
            mesh = new Mesh { name = "AnaKurdele", hideFlags = HideFlags.DontSave }; mesh.MarkDynamic();
            var uv = new Vector2[N * M]; var tri = new int[(N - 1) * (M - 1) * 6]; int q = 0;
            for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) uv[i * M + j] = new Vector2(j / (M - 1f), i / (N - 1f));
            for (int i = 0; i < N - 1; i++)
                for (int j = 0; j < M - 1; j++)
                {
                    int a = i * M + j;
                    tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + M; tri[q++] = a + 1; tri[q++] = a + M + 1; tri[q++] = a + M;
                }
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.triangles = tri;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        void OnDisable() { if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); mesh = null; } }

        /// <summary>Yol, dalda kurdelenin asılı durduğu çizgiyle başlar; ekran noktalarından geçerek kameraya gelir.</summary>
        void YoluKur(Vector3 kam)
        {
            var bas = AgacRuzgar.Dunya(Dugum); int c = yol.Length + 3; var p = new Vector3[c];
            p[0] = bas; p[1] = bas + new Vector3(0, -.8f, -.05f); p[2] = bas + new Vector3(.12f, -1.55f, -.45f);
            float th = Mathf.Tan(AgacKamera.Fov * .5f * Mathf.Deg2Rad);
            for (int i = 0; i < yol.Length; i++)
            {
                float u = Mathf.Max(yol[i].z, .7f);
                p[i + 3] = kam + new Vector3((yol[i].x * 2 - 1) * th * 16f / 9f * u, (yol[i].y * 2 - 1) * th * u, yol[i].z);
            }
            for (int k = 0; k < K; k++)
            {
                float x = k / (K - 1f) * (c - 1); int i = Mathf.Min((int)x, c - 2); float f = x - i;
                Vector3 a = i > 0 ? p[i - 1] : 2 * p[0] - p[1], b = p[i], d = p[i + 1], e = i + 2 < c ? p[i + 2] : 2 * p[c - 1] - p[c - 2];
                yp[k] = .5f * (2 * b + (d - a) * f + (2 * a - 5 * b + 4 * d - e) * f * f + (3 * b - a - 3 * d + e) * f * f * f);
                ys[k] = k == 0 ? 0 : ys[k - 1] + Vector3.Distance(yp[k], yp[k - 1]);
            }
            Vector3 w = Vector3.right;   // burulmasız çerçeve: kurdele yol boyunca doğal yatar
            for (int k = 0; k < K; k++)
            {
                yt[k] = (yp[Mathf.Min(k + 1, K - 1)] - yp[Mathf.Max(k - 1, 0)]).normalized;
                w = (w - yt[k] * Vector3.Dot(w, yt[k])).normalized;
                // işlemeli yüz uzaktayken izleyiciye dönük kalmaya eğilimlidir
                var wc = Vector3.Cross(yt[k], (yp[k] - kam).normalized); float m = wc.magnitude; if (Vector3.Dot(wc, w) < 0) wc = -wc;
                if (m > .05f) w = Vector3.Slerp(w, wc / m, .05f * m).normalized; yn[k] = w;
            }
        }
        void Ornek(float s, out Vector3 p, out Vector3 t, out Vector3 w)
        {
            s = Mathf.Clamp(s, 0, ys[K - 1]); int a = 0, b = K - 1;
            while (b - a > 1) { int m = (a + b) / 2; if (ys[m] <= s) a = m; else b = m; }
            float f = Mathf.InverseLerp(ys[a], ys[b], s);
            p = Vector3.Lerp(yp[a], yp[b], f); t = Vector3.Slerp(yt[a], yt[b], f); w = Vector3.Slerp(yn[a], yn[b], f);
        }

        public void Evaluate(float t, AgacRuzgar r)
        {
            Kur();
            var ks = kamera.GetComponent<AgacKamera>(); var kam = new Vector3(ks.kayma.x, ks.kayma.y, -AgacKamera.Uzaklik + ks.yaklasma);
            YoluKur(kam);
            float x = Mathf.Clamp01((t - kurtulma) / Mathf.Max(.1f, ucusSuresi)), son = ys[K - 1];
            for (int k = 0, en = 0; k < K; k++) if (yp[k].z < yp[en].z) { en = k; son = ys[k] + mercektenSonra; }   // merceğe en yakın nokta
            float ust = son * Mathf.Clamp01(ilerleme.Evaluate(x));   // üst ucun yol üzerindeki yeri
            float on = S(savrulma, kurtulma + .25f, t), b = S(kurtulma - .55f, kurtulma + 1.15f, t), st = r.Saat, w0 = st * dalgaHizi;
            var dal = r.Dal(Dugum); var dd = new Vector3(dal.x, -dal.y) / AgacRuzgar.PPU;
            float tur = donusTuru * Mathf.PI * 2 * S(0, 1, x);

            for (int i = 0; i < N; i++)
            {
                float a = i / (N - 1f), h = Mathf.Pow(a, 1.4f);
                // dalda: referanstaki biçim + esinti
                Vector2 L = Ara(sol, a), R = Ara(sag, a); Vector3 c0 = AgacRuzgar.Dunya((L + R) * .5f), y0 = AgacRuzgar.Dunya(R) - c0;
                float g = dalGenligi * r.Guc * (1 + on * 1.5f) / AgacRuzgar.PPU;
                c0 += dd + new Vector3(
                    h * g * (Mathf.Sin(st * 1.45f + 2.1f) * .6f + Mathf.Sin(st * 2.5f + 3.5f - a * 3.4f) * .4f) + h * on * .20f,
                    h * on * (.12f + .05f * Mathf.Sin(st * 3.1f)),
                    -h * on * (.35f + .2f * Mathf.Sin(st * 2.3f - a * 2.5f)));
                // havada: yolu izleyen gövde + ilerleyen dalga + küçük rastlantılar
                Ornek(ust + a * boy, out var p, out var tn, out var wn); var bn = Vector3.Cross(tn, wn);
                float yakin = Mathf.Clamp01((p.z - kam.z) / 5f), df = dalga * Mathf.Lerp(.35f, 1, yakin);
                p += bn * (df * Mathf.Sin(a * 7.5f - w0 * 3.1f) * (.45f + .55f * a)) + wn * (df * .6f * Mathf.Sin(a * 4.6f - w0 * 2.2f + 1.1f));
                p += new Vector3(Gurultu(st * .45f + a * .6f, 0), Gurultu(st * .5f + a * .6f, 11), 0) * (rastlanti * Mathf.Lerp(.15f, 1, yakin) * S(0, .2f, x));
                float th = tur + burulma * (Mathf.Sin(a * 3.6f - w0 * 1.5f) + .5f * Mathf.Sin(a * 6.1f - w0 * 2.3f + 2f)) * S(0, .25f, x) * Mathf.Lerp(.3f, 1, yakin) + Gurultu(st * .35f + a * .4f, 23) * rastlanti * Mathf.Lerp(.4f, 1, yakin);
                float ge = genislik * .5f * Mathf.Lerp(.5f, 1, S(0, .28f, a)) * Mathf.Lerp(1, .012f, S(.82f, 1f, a));
                var y1 = (wn * Mathf.Cos(th) + bn * Mathf.Sin(th)) * ge;
                float bi = Mathf.Clamp01(b * 1.5f - .5f * (1 - a)); bi = bi * bi * (3 - 2 * bi);   // uç önce havalanır, üst en son
                orta[i] = Vector3.Lerp(c0, p, bi);
                yari[i] = Vector3.Slerp(y0, y1, bi);
            }
            for (int i = 0; i < N; i++)
            {
                var tn = (orta[Mathf.Min(i + 1, N - 1)] - orta[Mathf.Max(i - 1, 0)]).normalized; var nr = Vector3.Cross(yari[i], tn).normalized;
                float a = i / (N - 1f), kv = .16f * b * Mathf.Sin(a * 5.2f - w0 * 1.9f), wl = yari[i].magnitude;   // kumaşın enine hafif çukurlaşması
                for (int j = 0; j < M; j++)
                {
                    float u = j / (M - 1f) * 2 - 1;
                    v[i * M + j] = orta[i] + yari[i] * u + nr * (kv * wl * (1 - u * u) * 2);
                    n[i * M + j] = (nr + yari[i].normalized * (kv * 4 * u)).normalized;
                }
            }
            mesh.vertices = v; mesh.normals = n; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            KameraUzakligi = 999; foreach (var q in orta) if (q.z > kam.z) KameraUzakligi = Mathf.Min(KameraUzakligi, q.z - kam.z);

            var mr = GetComponent<MeshRenderer>(); blok ??= new MaterialPropertyBlock(); mr.GetPropertyBlock(blok);
            blok.SetFloat("_Gecis", S(kurtulma - .6f, kurtulma + .9f, t)); mr.SetPropertyBlock(blok);
            mr.sortingOrder = ust > .45f ? ucustaSira : daldaSira;

            // ucundaki iki kristal: köşeye ve uca bağlı, yerçekimi ile hava arasında sallanır
            for (int k = 0; k < kristaller.Length; k++)
            {
                if (!kristaller[k]) continue;
                int i = k == 0 ? (int)(.735f * (N - 1)) : N - 1; var yer = k == 0 ? v[i * M + 1] : orta[i];
                var tn = (orta[i] - orta[i - 3]).normalized;
                var asagi = (Vector3.down + tn * (.9f * b) + new Vector3(Mathf.Sin(st * 2.2f + k * 2f) * (.07f + .22f * b), 0, 0)).normalized;
                var bak = (yer - kamera.transform.position).normalized;
                kristaller[k].SetPositionAndRotation(transform.TransformPoint(yer), Quaternion.LookRotation(bak, Vector3.ProjectOnPlane(-asagi, bak)));
                var sr = kristaller[k].GetComponent<SpriteRenderer>(); sr.sortingOrder = mr.sortingOrder - 1;
                float kb = (k == 0 ? .58f : .46f) * Mathf.Lerp(1, .5f, b); kristaller[k].localScale = new Vector3(kb, kb, 1);
                var rk = sr.color; rk.a = S(.9f, 1.9f, yer.z - kamera.transform.position.z); sr.color = rk;
            }
        }
    }
}
