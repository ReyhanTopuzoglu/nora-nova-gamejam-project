using NoraDili;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Tablo: boşluğun yanındaki parçaya tıklanınca parça boşluğa kayar. Son parça tablo tamamlanınca yerine gelir.</summary>
    public class SlidingPuzzleGame : MinigameBase
    {
        [SerializeField] Image background, thumbnail; [SerializeField] RectTransform frame, board; [SerializeField] TMP_Text moves, numbersLabel; [SerializeField] Button numbers, shuffle, finish; [SerializeField] AudioClip slideSound; [SerializeField] TMP_FontAsset font; [SerializeField] Sprite badge;
        [SerializeField] float slideSpeed = 14;
        SlidingPuzzleSettings s; int n; Vector2 cell; RectTransform[] tiles; TMP_Text[] labels; CanvasGroup last; int[] order; bool showNumbers;   // order[yer] = parça; n*n-1 boşluk
        public int[] Order => order;
        public int Empty => System.Array.IndexOf(order, n * n - 1);
        public int MoveCount { get; private set; }
        public bool Solved { get; private set; }

        protected override void OnBegin()
        {
            finish.gameObject.SetActive(false); s = Settings<SlidingPuzzleSettings>(); if (!s || !s.image) { Complete(); return; }
            n = s.size; background.sprite = s.background; background.enabled = s.background; thumbnail.sprite = s.image; numbers.onClick.AddListener(ToggleNumbers); shuffle.onClick.AddListener(Shuffle); finish.onClick.AddListener(Finish);
            float a = s.image.rect.width / s.image.rect.height, h = board.rect.height; var border = frame.sizeDelta - board.sizeDelta; board.sizeDelta = new Vector2(h * a, h); frame.sizeDelta = board.sizeDelta + border; cell = board.sizeDelta / n;
            tiles = new RectTransform[n * n]; labels = new TMP_Text[n * n]; order = new int[n * n]; var t = s.image.texture; var r = s.image.textureRect; float w = r.width / t.width / n, v = r.height / t.height / n;
            for (int i = 0; i < n * n; i++)
            {
                int k = i; var go = new GameObject("Kare_" + (i + 1), typeof(RectTransform), typeof(RawImage), typeof(Button)); go.transform.SetParent(board, false); var q = tiles[i] = (RectTransform)go.transform;
                q.anchorMin = q.anchorMax = q.pivot = new Vector2(0, 1); q.sizeDelta = cell - Vector2.one * 4; var im = go.GetComponent<RawImage>(); im.texture = t; im.uvRect = new Rect(r.x / t.width + i % n * w, r.y / t.height + (n - 1 - i / n) * v, w, v);
                var b = go.GetComponent<Button>(); var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav; b.onClick.AddListener(() => ClickTile(k));
                var z = new GameObject("NumaraZemini", typeof(RectTransform)).AddComponent<Image>(); z.transform.SetParent(q, false); z.sprite = badge; z.color = new Color(.1f, .07f, .16f, .88f); z.raycastTarget = false; var zr = z.rectTransform; zr.anchorMin = zr.anchorMax = zr.pivot = new Vector2(0, 1); zr.anchoredPosition = new Vector2(8, -8); zr.sizeDelta = new Vector2(58, 58);
                var l = labels[i] = new GameObject("Numara", typeof(RectTransform)).AddComponent<TextMeshProUGUI>(); l.transform.SetParent(zr, false); l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = Vector2.one; l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
                l.font = font; l.text = (i + 1).ToString(); l.fontSize = 42; l.alignment = TextAlignmentOptions.Center; l.raycastTarget = false; z.gameObject.SetActive(false);
            }
            last = tiles[n * n - 1].gameObject.AddComponent<CanvasGroup>(); Shuffle();
        }
        Vector2 Pos(int place) => new Vector2(place % n * cell.x + 2, -(place / n) * cell.y - 2);
        bool Near(int a, int b) => Mathf.Abs(a % n - b % n) + Mathf.Abs(a / n - b / n) == 1;
        bool IsSolved() { for (int i = 0; i < order.Length; i++) if (order[i] != i) return false; return true; }

        /// <summary>Çözülmüş tablodan geriye doğru kurallı hamlelerle karıştırır; bu yüzden her zaman çözülebilir.</summary>
        public void Shuffle()
        {
            if (Solved) return; for (int i = 0; i < order.Length; i++) order[i] = i; int e = order.Length - 1, prev = -1;
            for (int m = 0; m < s.shuffleMoves || IsSolved(); m++) { int k; do k = Random.Range(0, order.Length); while (!Near(k, e) || k == prev); (order[k], order[e]) = (order[e], order[k]); prev = e; e = k; }
            last.alpha = 0; last.blocksRaycasts = false; MoveCount = 0; feedback.Yaz(""); Draw(true);
        }
        void Draw(bool instant) { moves.Yaz("Hamle: " + MoveCount); if (instant) for (int i = 0; i < order.Length; i++) tiles[order[i]].anchoredPosition = Pos(i); }
        void Update() { if (tiles == null || order == null) return; for (int i = 0; i < order.Length; i++) if (tiles[order[i]]) tiles[order[i]].anchoredPosition = Vector2.Lerp(tiles[order[i]].anchoredPosition, Pos(i), 1 - Mathf.Exp(-slideSpeed * Time.unscaledDeltaTime)); }
        public void ClickTile(int tile)
        {
            if (Solved) return; int p = System.Array.IndexOf(order, tile), e = Empty; if (!Near(p, e)) { feedback.Yaz("Yalnızca boşluğun yanındaki parça kayar."); return; }
            (order[p], order[e]) = (order[e], order[p]); MoveCount++; feedback.Yaz(""); GameManager.Instance.Audio.PlayEffect(slideSound); Draw(false); if (IsSolved()) { Solved = true; StartCoroutine(Reveal()); }
        }
        void ToggleNumbers() { showNumbers = !showNumbers; for (int i = 0; i < labels.Length; i++) labels[i].transform.parent.gameObject.SetActive(showNumbers); numbersLabel.Yaz(showNumbers ? "Numaraları gizle" : "Numaraları göster"); }
        IEnumerator Reveal()
        {
            if (showNumbers) ToggleNumbers(); numbers.gameObject.SetActive(false); shuffle.gameObject.SetActive(false); yield return new WaitForSecondsRealtime(.35f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .8f) { last.alpha = t; foreach (var q in tiles) q.sizeDelta = cell - Vector2.one * 4 * (1 - t); yield return null; }
            last.alpha = 1; foreach (var q in tiles) q.sizeDelta = cell + Vector2.one; cell = board.sizeDelta / n; feedback.Yaz(s.solvedMessage); finish.gameObject.SetActive(true);
        }
        public void Finish() { if (Solved) Complete(); }
    }
}
