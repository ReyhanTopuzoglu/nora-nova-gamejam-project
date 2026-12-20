using System.Collections.Generic;
using Nora.Letter;
using UnityEngine;

namespace Nora.Fire
{
    /// <summary>
    /// Bir çizgi (pencere pervazı, saçak, mahya) boyunca yanan bağımsız alev. LetterStep olduğu için LetterSequence sürer:
    /// duration alevin tutuşma noktasından çizginin tamamına yayılma süresidir, sonrasında yanmaya devam eder.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class FlameLine : LetterStep
    {
        [Tooltip("Ev katmanının yerel uzayında alevin tabanı.")]
        public List<Vector2> path = new List<Vector2>();
        [Range(0f, 1f), Tooltip("Tutuşma noktası (yolun oranı).")] public float ignition = 0.5f;
        [Range(0f, 1.5f)] public float intensity = 1f;
        [Min(0.05f)] public float height = 1.5f;
        [Min(0.01f), Tooltip("Tabanın yumuşayarak başlama yüksekliği.")] public float baseFade = 0.14f;
        [Min(0.01f), Tooltip("Uçlarda incelme mesafesi.")] public float edgeFade = 0.35f;
        public float seed = 1f;
        [Tooltip("Açıkken alev yalnızca pencere camlarında görünür.")] public bool insideWindow;
        public Vector2 maskSize = new Vector2(16.72f, 9.41f);
        public int sortingOrder = -40;

        Mesh mesh; MeshRenderer mr; MaterialPropertyBlock mpb; float length; int builtHash;

        static readonly int IdTime = Shader.PropertyToID("_FireTime"), IdInt = Shader.PropertyToID("_Intensity"), IdSeed = Shader.PropertyToID("_Seed"),
            IdSpread = Shader.PropertyToID("_Spread"), IdOrigin = Shader.PropertyToID("_Origin"), IdLen = Shader.PropertyToID("_PathLength"),
            IdHeight = Shader.PropertyToID("_Height"), IdUse = Shader.PropertyToID("_UseMask"), IdSize = Shader.PropertyToID("_MaskSize"),
            IdBase = Shader.PropertyToID("_BaseFade"), IdEdge = Shader.PropertyToID("_EdgeFade");

        public float CurrentIntensity { get; private set; }

        void OnDestroy()
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        void Build()
        {
            int h = height.GetHashCode();
            foreach (var p in path) h = h * 31 + p.GetHashCode();
            if (mesh && h == builtHash) return;
            builtHash = h;
            if (!mesh) mesh = new Mesh { name = "FlameLine", hideFlags = HideFlags.DontSave };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            length = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0) length += Vector2.Distance(path[i - 1], path[i]);
                v.Add(path[i]); v.Add(path[i] + Vector2.up * height);
                uv.Add(new Vector2(length, 0f)); uv.Add(new Vector2(length, 1f));
                if (i == 0) continue;
                int b = i * 2;
                tri.AddRange(new[] { b - 2, b - 1, b + 1, b - 2, b + 1, b });
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public override void Evaluate(float t)
        {
            if (!mr) mr = GetComponent<MeshRenderer>();
            if (t <= 0f || path.Count < 2 || intensity <= 0f) { CurrentIntensity = 0f; mr.enabled = false; return; }
            Build();
            mr.enabled = true; mr.sortingOrder = sortingOrder;
            float p = Progress(t);
            CurrentIntensity = intensity * Mathf.Lerp(0.25f, 1f, LetterEase.InOutSine(p)) * LetterEase.Clamp01(t / 0.6f);
            float origin = ignition * length;
            float far = Mathf.Max(origin, length - origin) + 0.5f;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetFloat(IdTime, t); mpb.SetFloat(IdInt, CurrentIntensity); mpb.SetFloat(IdSeed, seed);
            mpb.SetFloat(IdSpread, Mathf.Lerp(0.35f, far, LetterEase.InOutSine(p))); mpb.SetFloat(IdOrigin, origin);
            mpb.SetFloat(IdBase, baseFade); mpb.SetFloat(IdEdge, edgeFade); mpb.SetFloat(IdLen, length); mpb.SetFloat(IdHeight, height);
            mpb.SetFloat(IdUse, insideWindow ? 1f : 0f); mpb.SetVector(IdSize, maskSize);
            mr.SetPropertyBlock(mpb);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.1f); Gizmos.matrix = transform.localToWorldMatrix;
            for (int i = 1; i < path.Count; i++) Gizmos.DrawLine(path[i - 1], path[i]);
        }
    }
}
