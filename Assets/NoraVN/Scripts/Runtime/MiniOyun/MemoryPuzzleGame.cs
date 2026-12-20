using NoraDili;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Lethe Nehri: tıklanan iki parça yer değiştirir. Görsel tamamlanınca kısa anı sahnesi oynar.</summary>
    public class MemoryPuzzleGame : MinigameBase
    {
        [SerializeField] RectTransform board; [SerializeField] CanvasGroup memoryRoot; [SerializeField] Image memoryImage; [SerializeField] TMP_Text memoryCaption; [SerializeField] Button memoryContinue;
        MemoryPuzzleSettings s; RawImage[] cells; GameObject[] marks; int[] order; int selected = -1;
        public int[] Order => order;
        public bool Solved { get; private set; }
        public bool CanContinue => memoryContinue.gameObject.activeInHierarchy;

        protected override void OnBegin()
        {
            memoryRoot.gameObject.SetActive(false); memoryContinue.onClick.AddListener(Finish); s = Settings<MemoryPuzzleSettings>(); if (!s || !s.image) { Complete(); return; }
            int n = s.columns * s.rows; cells = new RawImage[n]; marks = new GameObject[n]; order = new int[n]; for (int i = 0; i < n; i++) order[i] = i;
            do for (int i = n - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); } while (IsSolved());
            float a = s.image.rect.width / s.image.rect.height; var area = ((RectTransform)board.parent).rect.size; var size = area.x / area.y > a ? new Vector2(area.y * a, area.y) : new Vector2(area.x, area.x / a);
            board.sizeDelta = size; var c = new Vector2(size.x / s.columns, size.y / s.rows);
            for (int i = 0; i < n; i++)
            {
                int k = i; var go = new GameObject("Parca_" + i, typeof(RectTransform), typeof(RawImage), typeof(Button)); go.transform.SetParent(board, false); var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.sizeDelta = c - Vector2.one * 4; r.anchoredPosition = new Vector2(i % s.columns * c.x + 2, -(i / s.columns) * c.y - 2);
                cells[i] = go.GetComponent<RawImage>(); cells[i].texture = s.image.texture; go.GetComponent<Button>().onClick.AddListener(() => ClickPiece(k));
                var m = new GameObject("Secim", typeof(RectTransform), typeof(Image)); m.transform.SetParent(go.transform, false); var mr = (RectTransform)m.transform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one; mr.offsetMin = mr.offsetMax = Vector2.zero;
                var mi = m.GetComponent<Image>(); mi.color = new Color(1, .88f, .62f, .38f); mi.raycastTarget = false; marks[i] = m; m.SetActive(false);
            }
            Draw();
        }
        void Draw()
        {
            var t = s.image.texture; var r = s.image.textureRect; float w = r.width / t.width / s.columns, h = r.height / t.height / s.rows;
            for (int i = 0; i < cells.Length; i++) { int p = order[i]; cells[i].uvRect = new Rect(r.x / t.width + p % s.columns * w, r.y / t.height + (s.rows - 1 - p / s.columns) * h, w, h); marks[i].SetActive(i == selected); }
        }
        bool IsSolved() { for (int i = 0; i < order.Length; i++) if (order[i] != i) return false; return true; }
        public void ClickPiece(int i)
        {
            if (Solved) return;
            if (selected < 0) selected = i; else { (order[i], order[selected]) = (order[selected], order[i]); selected = -1; }
            Draw(); if (selected < 0 && IsSolved()) { Solved = true; StartCoroutine(Memory()); }
        }
        public void Finish() { if (Solved) Complete(); }
        IEnumerator Memory()
        {
            yield return new WaitForSecondsRealtime(.5f); memoryContinue.gameObject.SetActive(false); memoryImage.sprite = s.image; memoryCaption.Yaz(s.memoryCaption); memoryRoot.gameObject.SetActive(true);
            for (float t = 0; ; t += Time.unscaledDeltaTime)
            {
                memoryRoot.alpha = Mathf.Clamp01(t / .8f); memoryImage.rectTransform.localScale = Vector3.one * (1 + Mathf.Min(.06f, t * .012f));
                if (t >= s.memorySeconds) memoryContinue.gameObject.SetActive(true);
                yield return null;
            }
        }
    }
}
