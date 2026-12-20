using NoraDili;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Tablo yapbozu: parçalar soldaki boşluktan çerçeveye sürüklenir, doğru yerine yaklaşan parça oturur ve bir daha oynamaz.</summary>
    public class JigsawGame : MinigameBase
    {
        [SerializeField] Image background, thumbnail, guide, complete; [SerializeField] RectTransform frame, board, area, tray; [SerializeField] TMP_Text counter; [SerializeField] Button finish; [SerializeField] AudioClip snapSound;
        const float Scale = 1.5f;   // parça dokusunun ekrandaki boya oranı
        JigsawSettings s; Vector2 cell; readonly List<JigsawPiece> pieces = new List<JigsawPiece>(); readonly List<Object> made = new List<Object>();
        public IReadOnlyList<JigsawPiece> Pieces => pieces;
        public int Placed { get; private set; }
        public bool Solved { get; private set; }

        protected override void OnBegin()
        {
            finish.gameObject.SetActive(false); complete.gameObject.SetActive(false); finish.onClick.AddListener(Finish); s = Settings<JigsawSettings>(); if (!s || !s.image) { Complete(); return; }
            background.sprite = s.background; background.enabled = s.background; thumbnail.sprite = guide.sprite = complete.sprite = s.image; guide.color = new Color(1, 1, 1, s.guide);
            float a = s.image.rect.width / s.image.rect.height, h = board.rect.height; var border = frame.sizeDelta - board.sizeDelta; board.sizeDelta = new Vector2(h * a, h); frame.sizeDelta = board.sizeDelta + border; complete.rectTransform.sizeDelta = board.sizeDelta; cell = new Vector2(board.sizeDelta.x / s.columns, board.sizeDelta.y / s.rows);
            Cut(); Scatter(); Draw();
        }
        void OnDestroy() { foreach (var o in made) Destroy(o); }
        void Draw() => counter.Yaz($"{Placed} / {pieces.Count} parça");

        // --- parçaları kesme
        static int Side(int c, int r, int yon) => ((c * 7 + r * 13 + yon * 5) % 3) == 0 ? -1 : 1;   // iki komşunun ortak kenarında çıkıntının yönü
        void Cut()
        {
            int w = Mathf.RoundToInt(board.sizeDelta.x * Scale), h = Mathf.RoundToInt(board.sizeDelta.y * Scale); var t = s.image.texture; var tr = s.image.textureRect;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = RenderTexture.active; Graphics.Blit(t, rt, new Vector2(tr.width / t.width, tr.height / t.height), new Vector2(tr.x / t.width, tr.y / t.height));
            RenderTexture.active = rt; var full = new Texture2D(w, h, TextureFormat.RGBA32, false); full.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); var src = full.GetPixels32(); Destroy(full);
            float cw = (float)w / s.columns, ch = (float)h / s.rows, rad = Mathf.Min(cw, ch) * .15f, off = rad * .6f; int pad = Mathf.CeilToInt(rad + off) + 2;
            for (int r = 0; r < s.rows; r++) for (int c = 0; c < s.columns; c++)
            {
                float x0 = c * cw, y0 = (s.rows - 1 - r) * ch; int ox = Mathf.FloorToInt(x0) - pad, oy = Mathf.FloorToInt(y0) - pad, pw = Mathf.CeilToInt(cw) + 2 * pad, ph = Mathf.CeilToInt(ch) + 2 * pad; var px = new Color32[pw * ph];
                // kenar başına: daire merkezi (parça içi koordinat) ve çıkıntı mı girinti mi
                var knobs = new List<(Vector2 p, bool dis)>();
                if (c < s.columns - 1) { int y = Side(c, r, 0); knobs.Add((new Vector2(cw + y * off, ch / 2), y > 0)); }
                if (c > 0) { int y = Side(c - 1, r, 0); knobs.Add((new Vector2(y * off, ch / 2), y < 0)); }
                if (r < s.rows - 1) { int y = Side(c, r, 1); knobs.Add((new Vector2(cw / 2, -y * off), y > 0)); }
                if (r > 0) { int y = Side(c, r - 1, 1); knobs.Add((new Vector2(cw / 2, ch - y * off), y < 0)); }
                for (int j = 0; j < ph; j++) for (int i = 0; i < pw; i++)
                {
                    int sx = ox + i, sy = oy + j; float x = sx + .5f - x0, y = sy + .5f - y0, d = Mathf.Max(Mathf.Max(-x, x - cw), Mathf.Max(-y, y - ch));
                    foreach (var k in knobs) { float q = Vector2.Distance(new Vector2(x, y), k.p) - rad; d = k.dis ? Mathf.Min(d, q) : Mathf.Max(d, -q); }
                    if (d > 1) continue; var col = src[Mathf.Clamp(sy, 0, h - 1) * w + Mathf.Clamp(sx, 0, w - 1)]; float e = Mathf.Lerp(.45f, 1, Mathf.Clamp01(-d / 3));
                    px[j * pw + i] = new Color32((byte)(col.r * e), (byte)(col.g * e), (byte)(col.b * e), (byte)(255 * Mathf.Clamp01(.5f - d)));
                }
                var tex = new Texture2D(pw, ph, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(); var sp = Sprite.Create(tex, new Rect(0, 0, pw, ph), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect); made.Add(tex); made.Add(sp);
                var go = new GameObject("Parca_" + (pieces.Count + 1), typeof(RectTransform), typeof(Image), typeof(JigsawPiece)); go.layer = gameObject.layer; go.transform.SetParent(area, false); var p = go.GetComponent<JigsawPiece>(); p.Game = this; p.Image = go.GetComponent<Image>(); p.Image.sprite = sp; p.Image.alphaHitTestMinimumThreshold = .4f;
                var pr = p.Rect; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(.5f, .5f); pr.sizeDelta = new Vector2(pw, ph) / Scale; p.Home = board.anchoredPosition + frame.anchoredPosition - area.anchoredPosition + (new Vector2(ox + pw / 2f, oy + ph / 2f) - new Vector2(w, h) / 2) / Scale; pieces.Add(p);
            }
        }
        /// <summary>Parçaları soldaki boşluğa, karışık sırayla dizer.</summary>
        void Scatter()
        {
            var sira = new List<JigsawPiece>(pieces); for (int i = sira.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (sira[i], sira[j]) = (sira[j], sira[i]); }
            var size = tray.rect.size; int kol = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(sira.Count * size.x / size.y * cell.y / cell.x))), sat = Mathf.CeilToInt(sira.Count / (float)kol);
            for (int i = 0; i < sira.Count; i++) sira[i].Rect.anchoredPosition = tray.anchoredPosition + new Vector2(((i % kol + .5f) / kol - .5f) * size.x + Random.Range(-6f, 6f), (.5f - (i / kol + .5f) / sat) * size.y + Random.Range(-10f, 10f));
        }
        public Vector2 Clamp(Vector2 p) { var h = area.rect.size / 2 - cell / 2; return new Vector2(Mathf.Clamp(p.x, -h.x, h.x), Mathf.Clamp(p.y, -h.y, h.y)); }
        public void Drop(JigsawPiece p)
        {
            if (Solved || p.Locked || Vector2.Distance(p.Rect.anchoredPosition, p.Home) > s.snap * Mathf.Min(cell.x, cell.y)) return;
            p.Locked = true; p.Image.raycastTarget = false; p.Rect.anchoredPosition = p.Home; p.transform.SetAsFirstSibling(); Placed++; Draw(); GameManager.Instance.Audio.PlayEffect(snapSound);
            if (Placed == pieces.Count) { Solved = true; StartCoroutine(Reveal()); }
        }
        IEnumerator Reveal()
        {
            yield return new WaitForSecondsRealtime(.35f); complete.gameObject.SetActive(true); complete.transform.SetAsLastSibling();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .8f) { complete.color = new Color(1, 1, 1, t); yield return null; }
            complete.color = Color.white; feedback.Yaz(s.solvedMessage); GameManager.Instance.Audio.PlayVoice(s.solvedVoice); finish.gameObject.SetActive(true);
        }
        public void Finish() { if (Solved) Complete(); }
    }
}
