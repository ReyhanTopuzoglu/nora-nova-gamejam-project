using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LetheGolu
{
    /// <summary>font_metin sayfasından tam piksele oturan yazı. Metin Inspector'dan değiştirilebilir.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PikselYazi : MonoBehaviour
    {
        public Texture2D sayfa; public TextAsset olculer; [SerializeField, TextArea] string metin; public Color renk = Color.white;
        static readonly Color32 Golge = new Color32(24, 14, 46, 255); Dictionary<int, int[]> harfler; int satir, ust; Texture2D doku;

        public string Metin { get => metin; set { if (metin == value && doku) return; metin = value; Ciz(); } }
        void Awake() { if (!doku) Ciz(); }
        void OnDestroy() { if (doku) Destroy(doku); }

        void Ciz()
        {
            string metin = NoraDili.Dil.T(this.metin);
            if (harfler == null) { var s = olculer.text.Trim().Split('\n').Select(l => l.Trim().Split(' ').Select(int.Parse).ToArray()).ToArray(); satir = s[0][0]; ust = s[0][1]; harfler = s.Skip(1).ToDictionary(h => h[0]); }
            int[] H(char c) => harfler.TryGetValue(c, out var h) ? h : harfler['?'];
            var r = GetComponent<SpriteRenderer>(); if (doku) Destroy(doku); if (string.IsNullOrEmpty(metin)) { r.sprite = null; return; }
            int w = metin.Sum(c => H(c)[7]) + 3, b = satir + 2; w += w % 2; b += b % 2; doku = new Texture2D(w, b, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; doku.SetPixels32(new Color32[w * b]);
            foreach (bool golge in new[] { true, false })
            {
                int x = 1, k = golge ? 1 : 0; foreach (char c in metin)
                {
                    var h = H(c);
                    for (int i = 0; i < h[3]; i++) for (int j = 0; j < h[4]; j++)
                    {
                        if (sayfa.GetPixel(h[1] + i, h[2] + j).a < .5f) continue;
                        int px = x + h[5] + i + k, py = satir - ust + 1 + h[6] + j - k; if (px >= 0 && py >= 0 && px < w && py < b) doku.SetPixel(px, py, golge ? Golge : (Color32)renk);
                    }
                    x += h[7];
                }
            }
            doku.Apply(); r.sprite = Sprite.Create(doku, new Rect(0, 0, w, b), new Vector2(.5f, .5f), Girdi.PPU, 0, SpriteMeshType.FullRect);
        }
    }
}
