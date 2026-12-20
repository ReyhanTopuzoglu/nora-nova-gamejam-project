using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Nora.TerkEv
{
    /// <summary>
    /// Duvardaki tablonun yapbozu. Görsel romandaki yapbozun (12 parça, sürükle bırak) aynısı, bu kez tablonun kendi üstünde.
    /// Başta parçalar çerçevede karışık durur. E ile yaklaşınca iki yana açılır; doğru yerine yaklaşan parça oturur. Q, sağ tık ya da ESC ile bırakılır, oturan parçalar kalır.
    /// Nesnenin yerel düzlemi: x sağ, y yukarı, oyuncu -z tarafında.
    /// </summary>
    public class TabloYapboz : Etkilesimli
    {
        public Texture2D resim; [Tooltip("Parçaların yüzeyi; dokusu oyunda değişir")] public Material parcaYuzeyi;
        [Tooltip("Çerçevenin içi (m)")] public Vector2 boyut = new Vector2(0.71f, 1.18f);
        [Range(2, 6), Tooltip("Az parça daha kolaydır.")] public int sutun = 3; [Range(2, 6)] public int satir = 4;
        [Range(.1f, 1), Tooltip("Parça doğru yerine ne kadar yaklaşınca otursun (parça boyuna göre)")] public float tutma = .45f;
        [Tooltip("Yapboz sırasında gözün tabloya uzaklığı (m)")] public float uzaklik = 1.42f; public float gecisSuresi = .8f;
        [TextArea] public string ilkMesaj, bitisMesaji; public AudioSource ses; public AudioClip oturma;
        [Tooltip("Yapboz bitince. Çatı katına geçiş buraya bağlanır.")] public UnityEvent tamamlandi;

        public class Parca { public Transform t; public Vector2 ev, hedef; public bool oturdu; public float derinlik; public Quaternion egim = Quaternion.identity; }
        public readonly List<Parca> parcalar = new List<Parca>();
        public bool Acik { get; private set; }
        public bool Cozuldu { get; private set; }
        public int Oturan { get; private set; }
        public override string Ipucu => "Tabloyu incele";
        public override bool Etkin => base.Etkin && !Acik && !Cozuldu && !mesgul;

        readonly List<Object> uretilen = new List<Object>(); OyuncuEtkilesimi kim; bool mesgul; Parca elde; Vector2 pay, hucre; Vector3 kp; Quaternion kq;
        static readonly Color Renk = new Color(1, 1, 1, .5f);

        void Start() { hucre = new Vector2(boyut.x / sutun, boyut.y / satir); Kes(); Karistir(true); }
        void OnDestroy() { foreach (var o in uretilen) Destroy(o); }

        // ------------------------------------------------------------ parçaları kesme (görsel romandaki JigsawGame ile aynı çıkıntı düzeni)
        static int Yon(int c, int r, int k) => ((c * 7 + r * 13 + k * 5) % 3) == 0 ? -1 : 1;
        void Kes()
        {
            int h = 1536, w = Mathf.RoundToInt(h * boyut.x / boyut.y);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var eski = RenderTexture.active; Graphics.Blit(resim, rt); RenderTexture.active = rt;
            var tam = new Texture2D(w, h, TextureFormat.RGBA32, false); tam.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = eski; RenderTexture.ReleaseTemporary(rt); var src = tam.GetPixels32(); Destroy(tam);
            float cw = (float)w / sutun, ch = (float)h / satir, rad = Mathf.Min(cw, ch) * .15f, off = rad * .6f, m = boyut.y / h; int bos = Mathf.CeilToInt(rad + off) + 2;
            for (int r = 0; r < satir; r++) for (int c = 0; c < sutun; c++)
            {
                float x0 = c * cw, y0 = (satir - 1 - r) * ch; int ox = Mathf.FloorToInt(x0) - bos, oy = Mathf.FloorToInt(y0) - bos, pw = Mathf.CeilToInt(cw) + 2 * bos, ph = Mathf.CeilToInt(ch) + 2 * bos; var px = new Color32[pw * ph];
                var cik = new List<(Vector2 p, bool dis)>();
                if (c < sutun - 1) { int y = Yon(c, r, 0); cik.Add((new Vector2(cw + y * off, ch / 2), y > 0)); }
                if (c > 0) { int y = Yon(c - 1, r, 0); cik.Add((new Vector2(y * off, ch / 2), y < 0)); }
                if (r < satir - 1) { int y = Yon(c, r, 1); cik.Add((new Vector2(cw / 2, -y * off), y > 0)); }
                if (r > 0) { int y = Yon(c, r - 1, 1); cik.Add((new Vector2(cw / 2, ch - y * off), y < 0)); }
                for (int j = 0; j < ph; j++) for (int i = 0; i < pw; i++)
                {
                    int sx = ox + i, sy = oy + j; float x = sx + .5f - x0, y = sy + .5f - y0, d = Mathf.Max(Mathf.Max(-x, x - cw), Mathf.Max(-y, y - ch));
                    foreach (var k in cik) { float q = Vector2.Distance(new Vector2(x, y), k.p) - rad; d = k.dis ? Mathf.Min(d, q) : Mathf.Max(d, -q); }
                    var col = src[Mathf.Clamp(sy, 0, h - 1) * w + Mathf.Clamp(sx, 0, w - 1)]; float e = Mathf.Lerp(.5f, 1, Mathf.Clamp01(-d / 3.5f));
                    px[j * pw + i] = new Color32((byte)(col.r * e), (byte)(col.g * e), (byte)(col.b * e), (byte)(255 * Mathf.Clamp01(.5f - d)));
                }
                var tex = new Texture2D(pw, ph, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; tex.SetPixels32(px); tex.Apply(true);
                var mat = new Material(parcaYuzeyi); mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", Vector2.one); float a = pw * m / 2, b = ph * m / 2; var tg = new Vector4(1, 0, 0, -1);
                var me = new Mesh
                {
                    vertices = new[] { new Vector3(-a, -b), new Vector3(a, -b), new Vector3(a, b), new Vector3(-a, b) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                    normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, tangents = new[] { tg, tg, tg, tg }, colors = new[] { Renk, Renk, Renk, Renk }, triangles = new[] { 0, 2, 1, 0, 3, 2 }
                };
                uretilen.Add(tex); uretilen.Add(mat); uretilen.Add(me); var go = new GameObject("Parca_" + (parcalar.Count + 1), typeof(MeshFilter), typeof(MeshRenderer)); go.layer = gameObject.layer; go.transform.SetParent(transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = me; go.GetComponent<MeshRenderer>().sharedMaterial = mat; parcalar.Add(new Parca { t = go.transform, ev = new Vector2((ox + pw / 2f) * m - boyut.x / 2, (oy + ph / 2f) * m - boyut.y / 2) });
            }
        }

        /// <summary>Yerine oturmamış parçalar çerçevenin içinde birbirinin yerinde durur.</summary>
        void Karistir(bool hemen)
        {
            var bos = parcalar.FindAll(p => !p.oturdu); int n = bos.Count, k = n > 5 ? 5 : 1;
            for (int i = 0; i < n; i++)
            {
                var p = bos[i]; p.hedef = n == 1 ? p.ev + new Vector2(.03f, -.02f) : bos[(i + k) % n].ev; p.derinlik = -.004f - i * .0006f; p.egim = Quaternion.Euler(0, 0, i * 37 % 13 - 6);
                if (hemen) p.t.SetLocalPositionAndRotation(new Vector3(p.hedef.x, p.hedef.y, p.derinlik), p.egim);
            }
        }
        float YariEkran => uzaklik * Mathf.Tan(kim.kamera.fieldOfView * .5f * Mathf.Deg2Rad);
        /// <summary>Parçaları çerçevenin iki yanına karışık sırayla dizer.</summary>
        void Dagit()
        {
            var bos = parcalar.FindAll(p => !p.oturdu); for (int i = bos.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (bos[i], bos[j]) = (bos[j], bos[i]); }
            float en = Mathf.Clamp(YariEkran * kim.kamera.aspect - boyut.x / 2 - .16f, .5f, .86f); int sat = Mathf.CeilToInt(bos.Count / 4f);
            for (int i = 0; i < bos.Count; i++)
            {
                int yan = i % 2 == 0 ? -1 : 1, kol = i / 2 % 2, s = i / 4; var p = bos[i]; p.egim = Quaternion.identity; p.derinlik = -.045f - i * .0006f;
                p.hedef = new Vector2(yan * (boyut.x / 2 + .16f + en * (kol + .5f) / 2), ((sat - 1) * .5f - s) * hucre.y * 1.32f) + new Vector2(Random.Range(-.012f, .012f), Random.Range(-.015f, .015f));
            }
        }

        // ------------------------------------------------------------ oynama
        public override void Etkiles(OyuncuEtkilesimi o) { kim = o; StartCoroutine(Gir()); }
        IEnumerator Gir()
        {
            mesgul = true; kim.KontroluKapat(); var k = kim.kamera.transform; kp = k.localPosition; kq = k.localRotation; if (Oturan == 0 && !string.IsNullOrEmpty(ilkMesaj)) kim.arayuz.Mesaj(ilkMesaj);
            Dagit(); yield return Kay(k, transform.position - transform.forward * uzaklik, transform.rotation); Acik = true; mesgul = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Yaz();
        }
        IEnumerator Cik()
        {
            mesgul = true; Acik = false; elde = null; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; kim.arayuz.IncelemeYazisi(null); if (!Cozuldu) Karistir(false);
            var k = kim.kamera.transform; var y = k.parent; yield return Kay(k, y.TransformPoint(kp), y.rotation * kq); k.SetLocalPositionAndRotation(kp, kq); kim.KontroluAc(); mesgul = false; if (Cozuldu) tamamlandi?.Invoke();
        }
        IEnumerator Kay(Transform k, Vector3 p, Quaternion q)
        {
            Vector3 a = k.position; Quaternion b = k.rotation;
            for (float t = 0; t < 1; t += Time.deltaTime / gecisSuresi) { float s = Mathf.SmoothStep(0, 1, t); k.SetPositionAndRotation(Vector3.Lerp(a, p, s), Quaternion.Slerp(b, q, s)); yield return null; }
            k.SetPositionAndRotation(p, q);
        }
        void Yaz() => kim.arayuz.IncelemeYazisi($"{Oturan} / {parcalar.Count} parça      Fare: Parçayı sürükle      Q: Bırak");

        /// <summary>Ekran noktasının parçaların gezdiği düzlemdeki yeri (yerel, m).</summary>
        Vector2 Nokta(Vector2 ekran) { var r = kim.kamera.ScreenPointToRay(ekran); new Plane(transform.forward, transform.position - transform.forward * .045f).Raycast(r, out float u); return transform.InverseTransformPoint(r.GetPoint(u)); }

        void Update()
        {
            float y = 1 - Mathf.Exp(-9 * Time.deltaTime);
            foreach (var p in parcalar) if (p != elde) p.t.SetLocalPositionAndRotation(Vector3.Lerp(p.t.localPosition, new Vector3(p.hedef.x, p.hedef.y, p.derinlik), y), Quaternion.Slerp(p.t.localRotation, p.egim, y));
            if (!Acik || mesgul || Cozuldu) return; var f = Mouse.current; var kl = Keyboard.current;
            if ((kl != null && (kl.qKey.wasPressedThisFrame || kl.escapeKey.wasPressedThisFrame)) || (f != null && f.rightButton.wasPressedThisFrame)) { if (elde != null) Birak(); if (!Cozuldu) StartCoroutine(Cik()); return; }
            if (f == null) return; Vector2 n = Nokta(f.position.ReadValue());
            if (f.leftButton.wasPressedThisFrame)
            {
                float en = float.MaxValue;
                foreach (var p in parcalar)
                {
                    if (p.oturdu) continue; Vector2 d = n - (Vector2)p.t.localPosition;
                    if (Mathf.Abs(d.x) < hucre.x * .56f && Mathf.Abs(d.y) < hucre.y * .56f && d.sqrMagnitude < en) { en = d.sqrMagnitude; elde = p; pay = -d; }
                }
            }
            if (elde == null) return; float gy = YariEkran - .1f, gx = YariEkran * kim.kamera.aspect - .1f; Vector2 q = n + pay; q.x = Mathf.Clamp(q.x, -gx, gx); q.y = Mathf.Clamp(q.y, -gy, gy);
            elde.t.SetLocalPositionAndRotation(new Vector3(q.x, q.y, -.075f), Quaternion.identity); elde.hedef = q; if (f.leftButton.wasReleasedThisFrame || !f.leftButton.isPressed) Birak();
        }
        void Birak()
        {
            var p = elde; elde = null; p.derinlik = -.045f; if (Vector2.Distance(p.hedef, p.ev) > tutma * Mathf.Min(hucre.x, hucre.y)) return;
            p.oturdu = true; p.hedef = p.ev; p.derinlik = -.003f; Oturan++; if (ses) ses.PlayOneShot(oturma); Yaz(); if (Oturan == parcalar.Count) { Cozuldu = true; StartCoroutine(Bitir()); }
        }
        IEnumerator Bitir() { yield return new WaitForSeconds(.6f); kim.arayuz.IncelemeYazisi(null); kim.arayuz.Mesaj(bitisMesaji); yield return new WaitForSeconds(2.2f); yield return Cik(); }
    }
}
