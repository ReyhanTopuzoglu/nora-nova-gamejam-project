using System.Collections.Generic;
using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Her karede yeniden kurulan hafif dörtgen (quad) mesh'i. Piksel yazı ve parıltılar kullanır.</summary>
    public class QuadMeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        public Mesh Mesh { get; }
        public int QuadCount => verts.Count / 4;

        public QuadMeshBuilder(string name)
        {
            Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            Mesh.MarkDynamic();
        }

        public void Clear() { verts.Clear(); cols.Clear(); uvs.Clear(); tris.Clear(); }

        public void Add(Vector2 center, Vector2 half, Color color, float rotationDeg = 0f)
        {
            if (color.a <= 0.002f || half.x <= 0f || half.y <= 0f) return;
            int i = verts.Count;
            Vector2 ax = new Vector2(half.x, 0f), ay = new Vector2(0f, half.y);
            if (rotationDeg != 0f)
            {
                float r = rotationDeg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
                ax = new Vector2(c * half.x, s * half.x);
                ay = new Vector2(-s * half.y, c * half.y);
            }
            verts.Add(center - ax - ay); verts.Add(center - ax + ay); verts.Add(center + ax + ay); verts.Add(center + ax - ay);
            Color32 c32 = color;
            cols.Add(c32); cols.Add(c32); cols.Add(c32); cols.Add(c32);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        public void Apply()
        {
            Mesh.Clear();
            Mesh.SetVertices(verts);
            Mesh.SetColors(cols);
            Mesh.SetUVs(0, uvs);
            Mesh.SetTriangles(tris, 0);
            Mesh.RecalculateBounds();
        }
    }
}
