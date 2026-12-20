using UnityEngine;

namespace NovaCesme
{
    /// <summary>Görsel pikseli (1536x1404, sol üst köşe 0,0) ile dünya koordinatı arasında çeviri. 100 piksel = 1 birim.</summary>
    public static class NovaImage
    {
        public const float Width = 1536f, Height = 1404f, PPU = 100f;

        public static Vector2 ToWorld(float x, float y) => new Vector2((x - Width * 0.5f) / PPU, (Height * 0.5f - y) / PPU);
        public static Vector2 ToWorld(Vector2 px) => ToWorld(px.x, px.y);
        public static Vector2 ToPixel(Vector2 w) => new Vector2(w.x * PPU + Width * 0.5f, Height * 0.5f - w.y * PPU);
    }
}
