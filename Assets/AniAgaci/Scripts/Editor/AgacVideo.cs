using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AniAgaci.EditorTools
{
    /// <summary>Sahnedeki güncel ayarlarla 1920x1080 MP4 ya da tek kareler kaydeder (2 kat çözünürlükten küçültülür).</summary>
    public static class AgacVideo
    {
        const int W = 1920, H = 1080;
        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return d; }
        static string Klasor => Path.GetFullPath("../Nora-ani-agaci-cikti");

        [MenuItem("Tools/Anı Ağacı/MP4 olarak kaydet (1920x1080)")]
        static void Menu()
        {
            var s = UnityEngine.Object.FindFirstObjectByType<AgacSekans>();
            if (!s) { EditorUtility.DisplayDialog("Anı Ağacı", "Önce AniAgaci sahnesini aç.", "Tamam"); return; }
            Directory.CreateDirectory(Klasor);
            var f = Path.Combine(Klasor, "AniAgaci_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".mp4"); Kaydet(s, f, 60); EditorUtility.RevealInFinder(f);
        }

        public static void VideoCommandLine() => Calistir(s => Kaydet(s, Arg("-agacMp4", Path.Combine(Klasor, "AniAgaci_Preview_1080p60.mp4")), 60));

        /// <summary>-agacTimes "0,5,8": o anların görüntülerini kaydeder.</summary>
        public static void StillsCommandLine() => Calistir(s =>
        {
            string d = Arg("-agacOut", Klasor); Directory.CreateDirectory(d);
            foreach (var x in Arg("-agacTimes", "0,5,8").Split(','))
            {
                float t = float.Parse(x, CultureInfo.InvariantCulture); s.Evaluate(t);
                File.WriteAllBytes(Path.Combine(d, "an_" + t.ToString("00.00", CultureInfo.InvariantCulture) + ".jpg"), Cek(Camera.main).EncodeToJPG(93));
            }
            s.Evaluate(s.onizleme);
        });

        static void Calistir(Action<AgacSekans> a)
        {
            int k = 0;
            try { EditorSceneManager.OpenScene(AgacSahneKurucu.Sahne, OpenSceneMode.Single); Directory.CreateDirectory(Klasor); a(UnityEngine.Object.FindFirstObjectByType<AgacSekans>()); }
            catch (Exception e) { Debug.LogException(e); k = 1; }
            EditorApplication.Exit(k);
        }

        static Texture2D doku;
        static Texture2D Cek(Camera c)
        {
            var b = RenderTexture.GetTemporary(W * 2, H * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); b.filterMode = FilterMode.Bilinear;
            var k = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            c.aspect = (float)W / H; RenderPipeline.SubmitRenderRequest(c, new RenderPipeline.StandardRequest { destination = b }); Graphics.Blit(b, k);
            if (!doku) doku = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var o = RenderTexture.active; RenderTexture.active = k; doku.ReadPixels(new Rect(0, 0, W, H), 0, 0); doku.Apply(false); RenderTexture.active = o;
            RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(k); c.ResetAspect(); return doku;
        }

        static void Kaydet(AgacSekans s, string yol, int fps)
        {
            int n = Mathf.RoundToInt(s.Sure * fps);
            var v = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = (uint)(fps * 20), numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
            { frameRate = new MediaRational(fps), width = W, height = H, includeAlpha = false, targetBitRate = (uint)(float.Parse(Arg("-agacMbit", "45"), CultureInfo.InvariantCulture) * 1000000) };
            try { using (var e = new MediaEncoder(yol, v)) for (int f = 0; f < n; f++) { s.Evaluate(f / (float)fps); e.AddFrame(Cek(Camera.main)); } }
            finally { s.Evaluate(s.onizleme); }
            Debug.Log($"[AniAgaci] Video: {yol} ({n} kare, {fps} fps)");
        }
    }
}
