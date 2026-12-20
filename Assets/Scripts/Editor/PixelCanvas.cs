using System.IO;
using UnityEngine;

namespace PocketWatch.EditorTools
{
    /// <summary>Basit piksel tuvali: placeholder pixel art'ı kodla çizip PNG olarak kaydetmek için.</summary>
    internal sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        readonly Color32[] pixels;

        static readonly int[,] Bayer4 =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 }
        };

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            pixels = new Color32[width * height];
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public void Set(int x, int y, Color32 c)
        {
            if (InBounds(x, y)) pixels[y * Width + x] = c;
        }

        public Color32 Get(int x, int y) => InBounds(x, y) ? pixels[y * Width + x] : new Color32(0, 0, 0, 0);

        public bool IsFilled(int x, int y) => Get(x, y).a > 0;

        /// <summary>0..1 aralığındaki bir değeri sıralı titreşim (ordered dithering) ile paletteki bir indekse çevirir.</summary>
        public static int Dither(float value01, int levels, int x, int y)
        {
            float threshold = (Bayer4[y & 3, x & 3] + 0.5f) / 16f;
            float scaled = Mathf.Clamp01(value01) * (levels - 1);
            int baseIndex = Mathf.FloorToInt(scaled);
            float frac = scaled - baseIndex;
            return Mathf.Clamp(frac > threshold ? baseIndex + 1 : baseIndex, 0, levels - 1);
        }

        /// <summary>Deterministik gürültü (aynı koordinat hep aynı değeri verir).</summary>
        public static float Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Dolu piksellerin çevresindeki boş piksellere dış hat çizer.</summary>
        public void Outline(Color32 color)
        {
            var copy = (Color32[])pixels.Clone();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (copy[y * Width + x].a > 0) continue;
                bool near = false;
                for (int dy = -1; dy <= 1 && !near; dy++)
                for (int dx = -1; dx <= 1 && !near; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) != 1) continue;
                    int nx = x + dx, ny = y + dy;
                    if (InBounds(nx, ny) && copy[ny * Width + nx].a > 0) near = true;
                }
                if (near) pixels[y * Width + x] = color;
            }
        }

        public void SavePng(string assetPath)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
