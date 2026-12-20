using System.Collections.Generic;
using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Deterministik altın toz parıltıları. Noktalar bir daireden veya yerel uzaydaki çizgilerden doğar.
    /// ParticleSystem yerine kendi mesh'i vardır; böylece zamanla ileri/geri sarılabilir ve önizleme kaydında birebir aynıdır.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SparkleBurst : LetterStep
    {
        public int count = 60;
        public int seed = 1;
        [Tooltip("Boşsa daire kullanılır. Doluysa noktalar bu yerel çizgiler üzerinden doğar.")]
        public List<Vector2> emitPath = new List<Vector2>();
        public float circleRadius = 0.6f;
        [Tooltip("Parçacıkların doğduğu zaman aralığı (adım süresinin oranı).")]
        public float emitWindow = 0.5f;
        public float lifetime = 1.2f;
        public Vector2 speed = new Vector2(0.25f, 0.9f);
        public Vector2 drift = new Vector2(0f, 0.35f);
        public Vector2 size = new Vector2(0.025f, 0.07f);
        public Color colorA = new Color(1f, 0.86f, 0.5f, 1f);
        public Color colorB = new Color(1f, 0.97f, 0.8f, 1f);
        public string sortingLayer = "Default";
        public int sortingOrder = 70;

        QuadMeshBuilder builder;
        MeshRenderer mr;

        void Reset() { duration = 1.8f; }

        void EnsureInit()
        {
            if (builder == null) { builder = new QuadMeshBuilder("SparkleBurst"); GetComponent<MeshFilter>().sharedMesh = builder.Mesh; }
            if (!mr) mr = GetComponent<MeshRenderer>();
            mr.sortingLayerName = sortingLayer; mr.sortingOrder = sortingOrder;
        }

        void OnEnable() { EnsureInit(); }

        Vector2 PointOnPath(float u)
        {
            if (emitPath.Count == 0) return Vector2.zero;
            if (emitPath.Count == 1) return emitPath[0];
            float total = 0f;
            for (int i = 1; i < emitPath.Count; i++) total += Vector2.Distance(emitPath[i - 1], emitPath[i]);
            float d = u * total;
            for (int i = 1; i < emitPath.Count; i++)
            {
                float l = Vector2.Distance(emitPath[i - 1], emitPath[i]);
                if (d <= l || i == emitPath.Count - 1) return Vector2.Lerp(emitPath[i - 1], emitPath[i], l > 0 ? Mathf.Clamp01(d / l) : 0f);
                d -= l;
            }
            return emitPath[emitPath.Count - 1];
        }

        public override void Evaluate(float t)
        {
            EnsureInit();
            builder.Clear();
            if (t >= 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    float r0 = LetterEase.Hash(seed, i, 0), r1 = LetterEase.Hash(seed, i, 1), r2 = LetterEase.Hash(seed, i, 2), r3 = LetterEase.Hash(seed, i, 3);
                    float born = r0 * emitWindow * duration;
                    float life = lifetime * (0.6f + 0.6f * r1);
                    float a = (t - born) / life;
                    if (a < 0f || a > 1f) continue;
                    Vector2 origin; Vector2 dir;
                    if (emitPath.Count > 0)
                    {
                        origin = PointOnPath(r2) + new Vector2(r3 - 0.5f, LetterEase.Hash(seed, i, 7) - 0.5f) * 0.12f;
                        float ang = Mathf.Lerp(40f, 140f, LetterEase.Hash(seed, i, 4)) * Mathf.Deg2Rad;
                        dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    }
                    else
                    {
                        float ang = r2 * Mathf.PI * 2f;
                        dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        origin = dir * circleRadius * (0.55f + 0.45f * r3);
                    }
                    float sp = Mathf.Lerp(speed.x, speed.y, LetterEase.Hash(seed, i, 5));
                    float tt = a * life;
                    Vector2 pos = origin + dir * sp * LetterEase.OutCubic(a) * life * 0.6f + drift * tt;
                    float twinkle = 0.65f + 0.35f * Mathf.Sin((tt * 9f + r1 * 6.28f));
                    float fade = LetterEase.Smooth(0f, 0.12f, a) * (1f - LetterEase.Smooth(0.55f, 1f, a));
                    Color c = Color.Lerp(colorA, colorB, LetterEase.Hash(seed, i, 6));
                    c.a *= fade * twinkle;
                    float s = Mathf.Lerp(size.x, size.y, r3) * (1f - 0.4f * a);
                    builder.Add(pos, new Vector2(s, s), c);
                }
            }
            builder.Apply();
        }
    }
}
