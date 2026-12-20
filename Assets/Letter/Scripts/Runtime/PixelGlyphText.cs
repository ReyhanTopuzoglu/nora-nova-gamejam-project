using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Parşömenin alt bölümündeki gizli ikinci mesaj. Harfler küçük karelerden (pixel art) oluşur.
    /// Corruption (bozulma) 1 iken: bazı kareler eksiktir, bazı harfler başka harflerin kareleriyle karışır,
    /// bazı kareler yerinden kopup yükselir, küçük parçacıklara ayrılır ve kaybolur. Yazı okunamaz.
    /// Corruption 0'a indirilirse (Restore) metin eksiksiz ve okunur hâle gelir; ikinci sahnede yalnızca bu katman çözülür.
    /// Bütün davranış tohum (seed) ve zamana bağlı, deterministiktir.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class PixelGlyphText : MonoBehaviour
    {
        [Header("Metin (gizli ikinci mesaj)")]
        [TextArea(2, 6)] [SerializeField] string hiddenText = "ANIYI SERBEST BIRAK,\nKUŞ YENİDEN GELECEK\nVE YOLUN GERİ KALANI\nSANA AÇILACAK.";
        [Tooltip("Bir pikselin dünya birimindeki boyu.")]
        [SerializeField] float cellSize = 0.024f;
        [SerializeField] int letterGap = 1;
        [SerializeField] int lineGap = 2;
        [Tooltip("Kareler arası çok ince boşluk (0..0.4). Pikselli doku verir.")]
        [Range(0f, 0.4f)] [SerializeField] float cellInset = 0.08f;

        [Header("Renk")]
        [SerializeField] Color ink = new Color(0.25f, 0.15f, 0.08f, 0.9f);
        [SerializeField] Color ember = new Color(0.52f, 0.20f, 0.04f, 1f);

        [Header("Bozulma")]
        [Range(0f, 1f)] [SerializeField] float corruption = 1f;
        [Range(0f, 1f)] [SerializeField] float missingRatio = 0.3f;
        [Range(0f, 1f)] [SerializeField] float volatileRatio = 0.36f;
        [Range(0f, 1f)] [SerializeField] float scrambleRatio = 0.55f;
        [SerializeField] float riseHeight = 0.55f;
        [SerializeField] Vector2 cyclePeriod = new Vector2(2.6f, 5.2f);
        [SerializeField] int seed = 12;

        [Header("Görünürlük ve zaman")]
        [Range(0f, 1f)] [SerializeField] float reveal = 1f;
        [Tooltip("Açıksa zamanı kendisi ilerletir; bir adım (PixelTextRevealStep) sürüyorsa kapatılır.")]
        [SerializeField] bool selfAnimate = true;
        [SerializeField] int sortingOrder = 11;

        struct Cell { public Vector2 pos; public int letter; public bool scrambleCell; public int index; }
        readonly List<Cell> cells = new List<Cell>();
        bool layoutDirty = true;
        float animTime;
        QuadMeshBuilder builder;
        MeshRenderer mr;

        // istatistik (testler için)
        public int LastDrawnCells { get; private set; }
        public int LastFloatingCells { get; private set; }
        public int LastMissingCells { get; private set; }
        public int LastScrambledLetters { get; private set; }
        public int TrueCellCount { get; private set; }

        public string HiddenText { get => hiddenText; set { hiddenText = value; layoutDirty = true; Rebuild(); } }
        public float Corruption { get => corruption; set { corruption = Mathf.Clamp01(value); Rebuild(); } }
        public float Reveal { get => reveal; set { reveal = Mathf.Clamp01(value); } }
        public float AnimTime { get => animTime; set => animTime = value; }
        public bool SelfAnimate { get => selfAnimate; set => selfAnimate = value; }
        public float CellSize => cellSize;

        void OnEnable() { layoutDirty = true; Rebuild(); }
        void OnValidate() { layoutDirty = true; }

        void Update()
        {
            if (selfAnimate && Application.isPlaying) animTime += Time.deltaTime;
            Rebuild();
        }

        /// <summary>Gizli metni bozulmadan arındırır (ikinci sahne için). Uçuşan kareler yerine döner.</summary>
        public IEnumerator RestoreRoutine(float seconds = 2.5f)
        {
            float from = corruption, t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                Corruption = Mathf.Lerp(from, 0f, LetterEase.InOutSine(t / seconds));
                yield return null;
            }
            Corruption = 0f;
        }

        void Layout()
        {
            cells.Clear();
            var upper = (hiddenText ?? string.Empty).ToUpper(new CultureInfo("tr-TR"));
            var lines = upper.Replace("\r", "").Split('\n');
            int advance = PixelFont5x7.Width + letterGap;
            int lineH = PixelFont5x7.Rows + lineGap;
            int totalH = lines.Length * lineH - lineGap;
            int letterIndex = 0, cellIndex = 0;
            TrueCellCount = 0;
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                int w = Mathf.Max(0, line.Length * advance - letterGap);
                float x0 = -w * 0.5f;
                float y0 = totalH * 0.5f - li * lineH;
                for (int ci = 0; ci < line.Length; ci++, letterIndex++)
                {
                    char ch = line[ci];
                    if (ch == ' ') continue;
                    char alt = PixelFont5x7.RandomLetter(LetterEase.Hash(seed, letterIndex, 91));
                    var g = PixelFont5x7.Get(ch);
                    var ga = PixelFont5x7.Get(alt);
                    for (int r = 0; r < PixelFont5x7.Rows; r++)
                        for (int c = 0; c < PixelFont5x7.Width; c++)
                        {
                            bool on = g[r][c] == '#', onAlt = ga[r][c] == '#';
                            if (!on && !onAlt) continue;
                            var pos = new Vector2((x0 + ci * advance + c + 0.5f) * cellSize, (y0 - r - 0.5f) * cellSize);
                            if (on) { cells.Add(new Cell { pos = pos, letter = letterIndex, scrambleCell = false, index = cellIndex++ }); TrueCellCount++; }
                            if (onAlt) cells.Add(new Cell { pos = pos, letter = letterIndex, scrambleCell = true, index = cellIndex++ });
                        }
                }
            }
            layoutDirty = false;
        }

        public void Rebuild()
        {
            if (layoutDirty) Layout();
            if (builder == null) { builder = new QuadMeshBuilder("PixelGlyphText"); GetComponent<MeshFilter>().sharedMesh = builder.Mesh; }
            if (!mr) { mr = GetComponent<MeshRenderer>(); if (!Application.isPlaying && GetComponentInParent<RendererOrderGroup>() == null) mr.sortingOrder = sortingOrder; }
            builder.Clear();
            int drawn = 0, floating = 0, missing = 0;
            var scrambled = new HashSet<int>();
            float half = cellSize * 0.5f * (1f - cellInset);
            float t = animTime;
            float c = corruption;

            foreach (var cell in cells)
            {
                float rl = LetterEase.Hash(seed, cell.letter, 3);
                bool letterScrambled = rl < scrambleRatio * c;
                if (letterScrambled) scrambled.Add(cell.letter);
                if (cell.scrambleCell != letterScrambled) continue;

                float r0 = LetterEase.Hash(seed, cell.index, 11);
                float r1 = LetterEase.Hash(seed, cell.index, 12);
                float r2 = LetterEase.Hash(seed, cell.index, 13);
                float r3 = LetterEase.Hash(seed, cell.index, 14);
                float rr = LetterEase.Hash(seed, cell.index, 15);

                if (r0 < missingRatio * c) { missing++; continue; }

                float r4 = LetterEase.Hash(seed, cell.index, 16);
                float rise = riseHeight * (0.45f + 0.55f * r4);
                float appear = Mathf.Clamp01(reveal * 1.4f - rr * 0.4f);
                appear = appear * appear * (3f - 2f * appear);
                if (appear <= 0f) continue;

                Color col = ink;
                // satır bozulması: kısa anlık yatay kayma
                float slot = Mathf.Floor(t * 7f + LetterEase.Hash(seed, Mathf.RoundToInt(cell.pos.y / cellSize), 21) * 13f);
                float jitter = 0f;
                if (LetterEase.Hash(seed, (int)slot, Mathf.RoundToInt(cell.pos.y / cellSize) + 400) < 0.05f * c)
                    jitter = (LetterEase.Hash(seed, (int)slot, 77) < 0.5f ? -1f : 1f) * cellSize * 2f;

                bool isVolatile = r1 < volatileRatio * c;
                if (!isVolatile)
                {
                    col.a *= appear;
                    builder.Add(cell.pos + new Vector2(jitter, 0f), new Vector2(half, half), col);
                    drawn++;
                    continue;
                }

                float period = Mathf.Lerp(cyclePeriod.x, cyclePeriod.y, r2);
                float ph = Mathf.Repeat(t / period + r3, 1f);
                if (ph < 0.12f)
                {
                    // titreme
                    float flick = LetterEase.Hash(seed, cell.index, Mathf.FloorToInt(t * 18f)) < 0.3f ? cellSize : 0f;
                    col.a *= appear;
                    builder.Add(cell.pos + new Vector2(jitter + flick, 0f), new Vector2(half, half), col);
                    drawn++;
                }
                else if (ph < 0.42f)
                {
                    // kopma ve yükselme
                    float k = (ph - 0.12f) / 0.30f;
                    float e = LetterEase.InOutSine(k);
                    Vector2 off = new Vector2(Mathf.Sin(k * 3.1f + r2 * 6f) * cellSize * 1.5f, e * rise);
                    col = Color.Lerp(ink, ember, e);
                    col.a = Mathf.Lerp(ink.a, ember.a, e) * appear;
                    float grow = 1f + 0.9f * e;
                    var halo = ember; halo.a = 0.3f * e * appear;
                    builder.Add(cell.pos + off, new Vector2(half, half) * (grow * 2.2f), halo);
                    builder.Add(cell.pos + off, new Vector2(half, half) * grow, col);
                    floating++;
                }
                else if (ph < 0.72f)
                {
                    // küçük parçacıklara dağılma
                    float k = (ph - 0.42f) / 0.30f;
                    float e = LetterEase.OutCubic(k);
                    Vector2 basePos = cell.pos + new Vector2(Mathf.Sin(3.1f + r2 * 6f) * cellSize * 1.5f, rise);
                    float sub = half * Mathf.Lerp(1.3f, 0.45f, k);
                    Color pc = ember; pc.a = ember.a * (1f - LetterEase.Smooth(0.35f, 1f, k)) * appear;
                    for (int q = 0; q < 4; q++)
                    {
                        float ang = (q * 90f + 45f + LetterEase.Hash(seed, cell.index, 30 + q) * 50f - 25f) * Mathf.Deg2Rad;
                        float dist = cellSize * (0.8f + 4.5f * e) * (0.7f + 0.6f * LetterEase.Hash(seed, cell.index, 40 + q));
                        Vector2 p = basePos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist + new Vector2(0f, e * cellSize * 6f);
                        builder.Add(p, new Vector2(sub, sub), pc);
                    }
                    floating++;
                }
                else if (ph < 0.88f)
                {
                    missing++;
                }
                else
                {
                    // yerinde soluk yeniden beliriş
                    float k = (ph - 0.88f) / 0.12f;
                    col.a *= k * appear;
                    builder.Add(cell.pos, new Vector2(half, half), col);
                    drawn++;
                }
            }
            builder.Apply();
            LastDrawnCells = drawn; LastFloatingCells = floating; LastMissingCells = missing; LastScrambledLetters = scrambled.Count;
        }
    }
}
