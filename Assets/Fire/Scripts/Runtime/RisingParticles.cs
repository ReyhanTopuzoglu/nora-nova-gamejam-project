using System.Collections.Generic;
using Nora.Letter;
using UnityEngine;

namespace Nora.Fire
{
    /// <summary>Sürekli yükselen duman veya kıvılcım. SparkleBurst gibi deterministik, kendi mesh'ini kurar; duration yoğunlaşma süresidir.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RisingParticles : LetterStep
    {
        [Tooltip("Doğuş noktaları (ev katmanının yerel uzayı).")] public List<Vector2> origins = new List<Vector2>();
        public int count = 40;
        public int seed = 1;
        [Min(0.1f)] public float lifetime = 5f;
        [Range(0f, 1.5f)] public float intensity = 1f;
        public Vector2 velocity = new Vector2(0.35f, 1.1f);
        public float spread = 0.4f;
        [Tooltip("Yana savrulma genliği.")] public float sway = 0.3f;
        public Vector2 sizeStart = new Vector2(0.4f, 0.7f);
        public float sizeEnd = 2f;
        public Color colorStart = Color.white, colorEnd = Color.gray;
        public float rotate = 25f;
        public bool twinkle;
        public int sortingOrder = -30;

        QuadMeshBuilder builder; MeshRenderer mr;
        public int AliveCount => builder == null ? 0 : builder.QuadCount;

        public override void Evaluate(float t)
        {
            if (builder == null) { builder = new QuadMeshBuilder("RisingParticles"); GetComponent<MeshFilter>().sharedMesh = builder.Mesh; }
            if (!mr) mr = GetComponent<MeshRenderer>();
            mr.sortingOrder = sortingOrder;
            builder.Clear();
            if (t > 0f && origins.Count > 0)
                for (int i = 0; i < count; i++)
                {
                    float life = lifetime * (0.7f + 0.6f * LetterEase.Hash(seed, i, 99));
                    float x = t / life + LetterEase.Hash(seed, i, 98);
                    int k = Mathf.FloorToInt(x); float a = x - k, age = a * life, born = t - age;
                    if (born < 0f) continue;
                    float R(int n) => LetterEase.Hash(seed * 131 + i, k, n);
                    float dens = LetterEase.Smooth(0f, duration, born + 0.15f * duration);
                    if (R(0) > dens) continue;
                    Vector2 o = origins[Mathf.Min(origins.Count - 1, (int)(R(1) * origins.Count))] + new Vector2(R(2) - 0.5f, R(3) - 0.5f) * spread;
                    float sp = 0.65f + 0.7f * R(4);
                    float wob = Mathf.Sin(age * (1.2f + 2f * R(5)) + R(6) * 6.28f) * sway * a;
                    Vector2 pos = o + new Vector2(velocity.x * (0.4f + 0.9f * a) + (R(7) - 0.5f) * sway, velocity.y) * (sp * age) + new Vector2(wob, 0f);
                    Color c = Color.Lerp(colorStart, colorEnd, LetterEase.Smooth(0f, 0.6f, a));
                    c.a *= intensity * LetterEase.Smooth(0f, 0.15f, a) * (1f - LetterEase.Smooth(0.45f, 1f, a));
                    if (twinkle) c.a *= 0.6f + 0.4f * Mathf.Sin(age * 14f + R(8) * 6.28f);
                    float s0 = Mathf.Lerp(sizeStart.x, sizeStart.y, R(9)), s = s0 * Mathf.Lerp(1f, sizeEnd, LetterEase.OutCubic(a));
                    builder.Add(pos, new Vector2(s, s), c, R(10) * 360f + (R(11) - 0.5f) * 2f * rotate * age);
                }
            builder.Apply();
        }
    }
}
