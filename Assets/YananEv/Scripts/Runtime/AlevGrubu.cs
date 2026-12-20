using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nora.YananEv
{
    /// <summary>Bir yerdeki alev dillerinin tek mesh'i. Diller listesi düzenlenince mesh yenilenir; guc 0..1 ile açılıp kısılır.</summary>
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class AlevGrubu : MonoBehaviour
    {
        [Serializable] public struct Dil { public Vector3 konum; public float genislik, yukseklik, tohum, egim; }
        public List<Dil> diller = new List<Dil>();
        [Range(0f, 1.5f)] public float guc = 1f;
        static readonly int GucId = Shader.PropertyToID("_Guc");
        Mesh mesh; MaterialPropertyBlock blok; float uygulanan = -1f;

        void OnEnable() { Kur(); }
        void OnValidate() { uygulanan = -1f; }
        void OnDisable() { if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); } }
        void LateUpdate() { if (!Mathf.Approximately(uygulanan, guc)) GucUygula(); }

        void GucUygula()
        {
            var r = GetComponent<MeshRenderer>(); r.enabled = guc > 0.01f;
            if (Mathf.Approximately(guc, 1f)) r.SetPropertyBlock(null);      // tam güçte SRP Batcher korunur
            else { blok ??= new MaterialPropertyBlock(); blok.SetFloat(GucId, guc); r.SetPropertyBlock(blok); }
            uygulanan = guc;
        }

        public void Kur()
        {
            int n = diller.Count; var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var p = new List<Vector4>(n * 4); var c = new Color[n * 4]; var t = new int[n * 6];
            Bounds b = default;
            for (int i = 0; i < n; i++)
            {
                var d = diller[i];
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = d.konum; uv[i * 4 + k] = new Vector2((k & 1) * 2 - 1, k >> 1); p.Add(new Vector4(d.genislik, d.yukseklik, d.tohum, d.egim)); c[i * 4 + k] = Color.white; }
                int a = i * 4, q = i * 6; t[q] = a; t[q + 1] = a + 2; t[q + 2] = a + 1; t[q + 3] = a + 1; t[q + 4] = a + 2; t[q + 5] = a + 3;
                var e = new Bounds(d.konum + Vector3.up * d.yukseklik * 0.5f, new Vector3(d.genislik * 1.5f + 0.4f, d.yukseklik * 1.3f, d.genislik * 1.5f + 0.4f));
                if (i == 0) b = e; else b.Encapsulate(e);
            }
            if (!mesh) mesh = new Mesh { name = "Alev (çalışma anı)", hideFlags = HideFlags.HideAndDontSave };
            mesh.Clear(); mesh.vertices = v; mesh.uv = uv; mesh.SetUVs(1, p); mesh.colors = c; mesh.triangles = t; mesh.bounds = b;
            GetComponent<MeshFilter>().sharedMesh = mesh; GucUygula();
        }
    }
}
