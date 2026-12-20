using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PocketWatch.EditorTools
{
    /// <summary>
    /// GEÇİCİ (placeholder) pixel art üretir. Bunlar gerçek sanat eseri değildir; kodla çizilmiş,
    /// doğru boyut / pivot / katman yapısına sahip yer tutuculardır. Dosya adları "PH_" ile başlar.
    /// Aynı adlı dosya zaten varsa ÜZERİNE YAZILMAZ: gerçek çizimle değiştirdiğiniz dosya korunur.
    /// </summary>
    internal static class PlaceholderArtGenerator
    {
        public const int PPU = 32;

        // Palet: eskimiş pirinç/altın, koyu petrol, turkuaz
        static readonly Color32[] Gold =
        {
            Hex("2a1808"), Hex("5c3a14"), Hex("9a6a26"), Hex("d4a446"), Hex("fbe7a0")
        };
        static readonly Color32 Patina = Hex("2e5a4e");
        static readonly Color32[] Enamel =
        {
            Hex("061a20"), Hex("0b2a33"), Hex("124650"), Hex("1b5f66"), Hex("2a8486")
        };
        static readonly Color32 Turquoise = Hex("3fc9b8");
        static readonly Color32 DeepOutline = Hex("061218");

        public static Sprite Body(string dir) => Ensure(dir, "PH_Clock_Body.png", new Vector2(0.5f, 0.5f), DrawBody);
        public static Sprite Crown(string dir) => Ensure(dir, "PH_Clock_Crown.png", new Vector2(0.5f, 0f), DrawCrown);
        public static Sprite Dial(string dir) => Ensure(dir, "PH_Clock_Dial.png", new Vector2(0.5f, 0.5f), DrawDial);
        public static Sprite HourHand(string dir) => Ensure(dir, "PH_Clock_HourHand.png", new Vector2(4.5f / 9f, 7.5f / 31f), DrawHourHand);
        public static Sprite MinuteHand(string dir) => Ensure(dir, "PH_Clock_MinuteHand.png", new Vector2(4.5f / 9f, 8.5f / 46f), DrawMinuteHand);
        public static Sprite SecondHand(string dir) => Ensure(dir, "PH_Clock_SecondHand.png", new Vector2(3.5f / 7f, 9.5f / 48f), DrawSecondHand);
        public static Sprite CenterCap(string dir) => Ensure(dir, "PH_Clock_CenterCap.png", new Vector2(0.5f, 0.5f), DrawCenterCap);
        public static Sprite Glass(string dir) => Ensure(dir, "PH_Clock_Glass.png", new Vector2(0.5f, 0.5f), DrawGlass);
        public static Sprite GlassMask(string dir) => Ensure(dir, "PH_Clock_GlassMask.png", new Vector2(0.5f, 0.5f), () => Disc(84, 41f, new Color32(255, 255, 255, 255)));
        public static Sprite Shadow(string dir) => Ensure(dir, "PH_Clock_Shadow.png", new Vector2(0.5f, 0.5f), () => Disc(96, 46f, new Color32(0, 0, 0, 255)));
        public static Sprite ChainLinkA(string dir) => Ensure(dir, "PH_Chain_LinkA.png", new Vector2(0.5f, 0.5f), DrawLinkA);
        public static Sprite ChainLinkB(string dir) => Ensure(dir, "PH_Chain_LinkB.png", new Vector2(0.5f, 0.5f), DrawLinkB);
        public static Sprite GlintStrip(string dir) => Ensure(dir, "PH_FX_GlintStrip.png", new Vector2(0.5f, 0.5f), DrawGlintStrip);
        public static Sprite Dust(string dir) => Ensure(dir, "PH_FX_GoldDust.png", new Vector2(0.5f, 0.5f), DrawDust);
        public static Sprite Background(string dir) => Ensure(dir, "PH_BG_PetrolVignette.png", new Vector2(0.5f, 0.5f), DrawBackground);

        // ------------------------------------------------------------------ import

        static Sprite Ensure(string dir, string fileName, Vector2 pivot, Func<PixelCanvas> draw)
        {
            string path = $"{dir}/{fileName}";
            if (!File.Exists(path))
            {
                draw().SavePng(path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporter(path, pivot);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Pixel art için doğru içe aktarma: Point filtre, sıkıştırma yok, mipmap yok, 32 PPU.</summary>
        public static void ConfigureImporter(string path, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ drawing

        static PixelCanvas DrawBody()
        {
            const int size = 96;
            var c = new PixelCanvas(size, size);
            Vector2 center = new Vector2(47.5f, 47.5f);
            const float outerR = 46f, innerR = 38.5f;
            Vector2 light = new Vector2(-0.6f, 0.8f).normalized;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float d = p.magnitude;
                if (d > outerR || d < innerR) continue;

                Vector2 n = p / Mathf.Max(d, 0.001f);
                float t = (d - innerR) / (outerR - innerR);           // 0 iç kenar, 1 dış kenar
                float facing = Vector2.Dot(n, light);                   // -1..1
                float bevel = t > 0.5f ? facing : -facing * 0.7f;       // dış yüz ışığa döner, iç yüz tersine
                float v = 0.5f + bevel * 0.42f;

                // ince işçilik: orta yivde süsleme noktaları
                float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                bool groove = Mathf.Abs(t - 0.5f) < 0.08f;
                bool bead = groove && Mathf.Abs(Mathf.Repeat(angle, 10f) - 5f) < 1.2f;

                int idx = PixelCanvas.Dither(v, 4, x, y) + 1;           // 1..4 (outline hariç)
                if (groove && !bead) idx = Mathf.Max(1, idx - 1);
                if (bead) idx = 4;

                Color32 col = Gold[Mathf.Clamp(idx, 1, 4)];
                // eskime: gölge tarafta seyrek patina ve koyulaşma
                float h = PixelCanvas.Hash(x, y, 7);
                if (facing < -0.2f && h > 0.965f) col = Patina;
                else if (h > 0.93f) col = Gold[Mathf.Max(1, idx - 1)];

                if (d > outerR - 1f || d < innerR + 0.8f) col = Gold[0];
                c.Set(x, y, col);
            }
            return c;
        }

        static PixelCanvas DrawCrown()
        {
            var c = new PixelCanvas(20, 28);
            // Sap
            for (int y = 0; y <= 3; y++)
            for (int x = 7; x <= 12; x++)
                c.Set(x, y, x == 7 ? Gold[3] : x >= 11 ? Gold[1] : Gold[2]);
            // Tırtıklı kurma düğmesi
            for (int y = 4; y <= 11; y++)
            for (int x = 5; x <= 14; x++)
            {
                Color32 col = (x % 2 == 0) ? Gold[3] : Gold[1];
                if (y == 4 || y == 11) col = Gold[1];
                if (y == 10 && x % 2 == 0) col = Gold[4];
                c.Set(x, y, col);
            }
            // Boyun
            for (int y = 12; y <= 13; y++)
            for (int x = 8; x <= 11; x++)
                c.Set(x, y, x == 8 ? Gold[3] : Gold[2]);
            // Halka (bow)
            Vector2 rc = new Vector2(9.5f, 20.5f);
            Vector2 light = new Vector2(-0.6f, 0.8f).normalized;
            for (int y = 13; y < 28; y++)
            for (int x = 0; x < 20; x++)
            {
                float dx = x - rc.x, dy = y - rc.y;
                float outer = (dx * dx) / (9f * 9f) + (dy * dy) / (7f * 7f);
                float inner = (dx * dx) / (6f * 6f) + (dy * dy) / (4f * 4f);
                if (outer > 1f || inner < 1f) continue;
                float facing = Vector2.Dot(new Vector2(dx, dy).normalized, light);
                int idx = PixelCanvas.Dither(0.5f + facing * 0.45f, 4, x, y) + 1; // 1..4
                c.Set(x, y, Gold[idx]);
            }
            c.Outline(Gold[0]);
            return c;
        }

        static PixelCanvas DrawDial()
        {
            const int size = 80;
            var c = new PixelCanvas(size, size);
            Vector2 center = new Vector2(39.5f, 39.5f);
            const float r = 38f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float d = p.magnitude;
                if (d > r) continue;
                float angle = Mathf.Atan2(p.y, p.x);

                // emaye: merkezde açık petrol, kenara doğru koyu + guilloché ışınsal desen
                float v = Mathf.Lerp(0.78f, 0.18f, d / r);
                v += Mathf.Sin(angle * 36f) * 0.06f * (d / r);
                Color32 col = Enamel[PixelCanvas.Dither(v, Enamel.Length, x, y)];

                if (Mathf.Abs(d - 34.5f) < 0.55f) col = Gold[1];          // dakika çemberi
                if (Mathf.Abs(d - 12f) < 0.5f) col = Enamel[4];           // iç süs çemberi
                if (d > r - 1f) col = Gold[0];
                c.Set(x, y, col);
            }

            // 60 dakika çentiği
            for (int m = 0; m < 60; m++)
            {
                float a = Mathf.PI / 2f - m * Mathf.PI * 2f / 60f;
                int px = Mathf.RoundToInt(center.x + Mathf.Cos(a) * 33f);
                int py = Mathf.RoundToInt(center.y + Mathf.Sin(a) * 33f);
                c.Set(px, py, m % 5 == 0 ? Gold[4] : Gold[2]);
            }

            // 12 saat işareti (12'de çift çubuk), 3-6-9'da turkuaz taş
            for (int h = 0; h < 12; h++)
            {
                float a = Mathf.PI / 2f - h * Mathf.PI * 2f / 12f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 side = new Vector2(-dir.y, dir.x);
                for (float s = 26f; s <= 32f; s += 0.5f)
                {
                    Vector2 q = center + dir * s;
                    c.Set(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), Gold[3]);
                    if (h == 0)
                    {
                        Vector2 q2 = q + side * 1.6f, q3 = q - side * 1.6f;
                        c.Set(Mathf.RoundToInt(q2.x), Mathf.RoundToInt(q2.y), Gold[4]);
                        c.Set(Mathf.RoundToInt(q3.x), Mathf.RoundToInt(q3.y), Gold[3]);
                    }
                }
                if (h % 3 == 0 && h != 0)
                {
                    Vector2 g = center + dir * 23f;
                    c.Set(Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.y), Turquoise);
                }
            }
            return c;
        }

        static PixelCanvas DrawHourHand()
        {
            var c = new PixelCanvas(9, 31);
            int[] half = new int[31];
            for (int i = 0; i < half.Length; i++) half[i] = -1;
            for (int y = 2; y <= 4; y++) half[y] = 1;
            half[5] = 1; half[6] = 2; half[7] = 2; half[8] = 2; half[9] = 1;
            for (int y = 10; y <= 19; y++) half[y] = 1;
            half[20] = 1; half[21] = 2; half[22] = 3; half[23] = 3; half[24] = 2; half[25] = 1;
            for (int y = 26; y <= 28; y++) half[y] = 0;
            FillHand(c, half, 4, hollowRows: new[] { 22, 23 });
            c.Set(4, 7, Gold[0]); // pim deliği
            c.Outline(DeepOutline);
            return c;
        }

        static PixelCanvas DrawMinuteHand()
        {
            var c = new PixelCanvas(9, 46);
            int[] half = new int[46];
            for (int i = 0; i < half.Length; i++) half[i] = -1;
            half[1] = 1; half[2] = 2; half[3] = 2; half[4] = 2; half[5] = 1; // karşı ağırlık
            half[6] = 1; half[7] = 2; half[8] = 2; half[9] = 2; half[10] = 1; // göbek
            for (int y = 11; y <= 33; y++) half[y] = 0;
            half[34] = 1; half[35] = 2; half[36] = 1;
            for (int y = 37; y <= 42; y++) half[y] = 0;
            FillHand(c, half, 4, hollowRows: new[] { 3, 35 });
            c.Set(4, 8, Gold[0]);
            c.Outline(DeepOutline);
            return c;
        }

        /// <summary>İnce turkuaz saniye ibresi: karşı ağırlık, altın göbek, uzun gövde, belirgin uç. 12'yi gösterir.</summary>
        static PixelCanvas DrawSecondHand()
        {
            var c = new PixelCanvas(7, 48);
            const int cx = 3;
            Color32 teal = Turquoise;
            Color32 tealDark = Enamel[4];

            for (int y = 2; y <= 5; y++)                       // karşı ağırlık
            for (int x = cx - 1; x <= cx + 1; x++)
                c.Set(x, y, x == cx + 1 ? tealDark : teal);
            for (int y = 6; y <= 7; y++) c.Set(cx, y, teal);
            for (int y = 8; y <= 10; y++)                      // göbek
            for (int x = cx - 1; x <= cx + 1; x++)
                c.Set(x, y, x == cx - 1 ? Gold[4] : Gold[3]);
            c.Set(cx, 9, Gold[0]);                             // pim deliği
            for (int y = 11; y <= 40; y++) c.Set(cx, y, teal); // gövde
            for (int y = 41; y <= 45; y++) c.Set(cx, y, teal); // uç
            c.Set(cx - 1, 42, teal);
            c.Set(cx + 1, 42, tealDark);
            c.Outline(DeepOutline);
            return c;
        }

        static void FillHand(PixelCanvas c, int[] half, int cx, int[] hollowRows)
        {
            for (int y = 0; y < half.Length; y++)
            {
                int h = half[y];
                if (h < 0) continue;
                for (int x = cx - h; x <= cx + h; x++)
                {
                    Color32 col = h == 0 ? Gold[3] : x < cx ? Gold[3] : x == cx ? Gold[4] : Gold[1];
                    if (h >= 2 && x == cx && Array.IndexOf(hollowRows, y) >= 0) continue; // açık işçilik
                    c.Set(x, y, col);
                }
            }
        }

        static PixelCanvas DrawCenterCap()
        {
            var c = new PixelCanvas(7, 7);
            for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
            {
                float dx = x - 3f, dy = y - 3f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 2.6f) continue;
                Color32 col = (dx + dy) < -1f ? Gold[4] : (dx + dy) > 1f ? Gold[1] : Gold[3];
                c.Set(x, y, col);
            }
            c.Outline(Gold[0]);
            return c;
        }

        static PixelCanvas DrawGlass()
        {
            const int size = 84;
            var c = new PixelCanvas(size, size);
            Vector2 center = new Vector2(41.5f, 41.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float d = p.magnitude;
                if (d > 41f) continue;
                float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                byte a = 16;
                if (d > 39.5f) a = 70;
                bool upperLeft = angle > 105f && angle < 165f && d > 31f && d < 36.5f;
                bool lowerRight = angle > -75f && angle < -25f && d > 33f && d < 36f;
                if (upperLeft) a = (byte)((x + y) % 2 == 0 ? 110 : 70);
                if (lowerRight) a = 40;
                c.Set(x, y, new Color32(200, 245, 238, a));
            }
            // küçük speküler parlama
            for (int y = 0; y < 2; y++)
            for (int x = 0; x < 3; x++)
                c.Set(26 + x, 60 + y, new Color32(255, 255, 255, 210));
            c.Set(31, 63, new Color32(255, 255, 255, 170));
            return c;
        }

        static PixelCanvas DrawGlintStrip()
        {
            var c = new PixelCanvas(12, 110);
            byte[] profile = { 0, 60, 140, 255, 255, 140, 60, 0, 0, 120, 0, 0 };
            for (int y = 0; y < 110; y++)
            for (int x = 0; x < 12; x++)
                if (profile[x] > 0) c.Set(x, y, new Color32(255, 255, 240, profile[x]));
            return c;
        }

        static PixelCanvas DrawLinkA()
        {
            return FromRows(new[]
            {
                ".HLLLM.",
                "L.....D",
                "M.....D",
                ".MDDDD."
            });
        }

        static PixelCanvas DrawLinkB()
        {
            return FromRows(new[]
            {
                "HLLLLLM",
                "MDDDDDD"
            });
        }

        static PixelCanvas DrawDust()
        {
            return FromRows(new[]
            {
                ".M.",
                "MHM",
                ".M."
            });
        }

        static PixelCanvas DrawBackground()
        {
            const int w = 480, h = 270;
            var c = new PixelCanvas(w, h);
            Color32[] ramp = { Hex("040f14"), Enamel[0], Enamel[1], Enamel[2] };
            Vector2 center = new Vector2(240f, 150f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y * 1.4f), new Vector2(center.x, center.y * 1.4f)) / 300f;
                float v = Mathf.Clamp01(1f - d) * 0.9f;
                Color32 col = ramp[PixelCanvas.Dither(v, ramp.Length, x, y)];
                if (PixelCanvas.Hash(x, y, 3) > 0.9988f) col = Enamel[3];
                c.Set(x, y, col);
            }
            return c;
        }

        // ------------------------------------------------------------------ helpers

        static PixelCanvas Disc(int size, float radius, Color32 color)
        {
            var c = new PixelCanvas(size, size);
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - center, dy = y - center;
                if (dx * dx + dy * dy <= radius * radius) c.Set(x, y, color);
            }
            return c;
        }

        /// <summary>Satır dizisinden sprite çizer. Üst satır = en üst piksel. H/L/M/D = altın tonları.</summary>
        static PixelCanvas FromRows(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var c = new PixelCanvas(w, h);
            for (int r = 0; r < h; r++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[r][x];
                int idx = ch switch { 'H' => 4, 'L' => 3, 'M' => 2, 'D' => 1, 'O' => 0, _ => -1 };
                if (idx >= 0) c.Set(x, h - 1 - r, Gold[idx]);
            }
            return c;
        }

        static Color32 Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var col);
            return col;
        }
    }
}
