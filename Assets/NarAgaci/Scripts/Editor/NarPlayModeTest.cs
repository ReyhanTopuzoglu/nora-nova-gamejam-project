using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarAgaci.EditorTools
{
    /// <summary>
    /// Komut satırından Play Mode testi: sahneyi oynatır, kareleri proje dışına kaydeder,
    /// narın durumlarını ve Console hatalarını raporlar.
    /// </summary>
    [InitializeOnLoad]
    public static class NarPlayModeTest
    {
        const string Key = "NarAgaci.PMT";
        const int Fps = 30;
        static int errors, lastFrame = -1, frames;
        static double started;
        static Texture2D tex;
        static BinaryWriter video;
        static readonly StringBuilder report = new StringBuilder();
        static PomegranateDrop.State lastState;
        static float detachT = -1, landT = -1, restT = -1, minY = 99;

        static NarPlayModeTest() { if (SessionState.GetBool(Key, false)) Hook(); }

        static string Arg(string n, string d)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1];
            return d;
        }

        public static void RunCommandLine()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + ".out", Arg("-narOut", Path.GetFullPath("../Nar-preview-cikti")));
            EditorSceneManager.OpenScene(NarSceneBuilder.ScenePath, OpenSceneMode.Single);
            Hook();
            EditorApplication.EnterPlaymode();
        }

        static void Hook()
        {
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
            started = EditorApplication.timeSinceStartup;
        }

        static void Log(string m, string s, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; report.AppendLine("CONSOLE " + t + ": " + m); }
        }

        static string Dir => SessionState.GetString(Key + ".out", ".");

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - started > 400) { Finish($"ZAMAN AŞIMI (kare {frames}, durum {lastState})", false); return; }
            if (!EditorApplication.isPlaying) return;
            if (Time.captureFramerate != Fps) Time.captureFramerate = Fps;
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            var drop = UnityEngine.Object.FindFirstObjectByType<PomegranateDrop>();
            var wind = UnityEngine.Object.FindFirstObjectByType<NarWindController>();
            if (!drop || !wind) { Finish("Sahne nesneleri bulunamadı", false); return; }
            float t = Time.time;
            // Kayıt 3:2 çekilir; batch modundaki sanal ekran oranı kadrajı etkilemesin.
            var fit = Camera.main.GetComponent<NarCameraFit>(); if (fit && fit.enabled) fit.enabled = false;
            Camera.main.orthographicSize = 5.12f;

            if (drop.CurrentState != lastState)
            {
                report.AppendLine($"{t:0.00} sn: {lastState} -> {drop.CurrentState} @ {(Vector2)drop.transform.position}");
                if (drop.CurrentState == PomegranateDrop.State.Falling) detachT = t;
                if (drop.CurrentState == PomegranateDrop.State.Rolling) landT = t;
                if (drop.CurrentState == PomegranateDrop.State.Resting) restT = t;
                lastState = drop.CurrentState;
            }
            if (landT > 0 && restT < 0) minY = Mathf.Min(minY, drop.transform.position.y);

            if (video == null)
            {
                Directory.CreateDirectory(Dir);
                video = new BinaryWriter(File.Create(Dir + "/frames.bin"));
                video.Write(Fps);
            }
            var j = Shot(Camera.main, 1152, 768).EncodeToJPG(90);
            video.Write(j.Length); video.Write(j); frames++;
            if (frames % 30 == 0) Debug.Log($"[NarTest] kare {frames}, oyun zamanı {t:0.00}, gerçek {EditorApplication.timeSinceStartup - started:0.0} sn, durum {drop.CurrentState}");
            foreach (float s in new[] { 1f, 1.5f, 6f, 8f })
                if (Mathf.Abs(t - s) < 0.5f / Fps) File.WriteAllBytes(Dir + "/still_" + s.ToString("00.0", CultureInfo.InvariantCulture) + ".png", Shot(Camera.main, 1536, 1024).EncodeToPNG());

            bool done = restT > 0 && t > restT + 1.5f;
            if (done || t > 25f)
            {
                File.WriteAllBytes(Dir + "/still_final.png", Shot(Camera.main, 1536, 1024).EncodeToPNG());
                var p = (Vector2)drop.transform.position;
                bool ok = done && errors == 0 && detachT > 0 && landT > detachT && wind.WindTime > 1f;
                report.AppendLine($"Kopma {detachT:0.00} sn, yere değme {landT:0.00} sn, durma {restT:0.00} sn, son konum {p} (resim px ~ {p.x * 100 + 768:0}, {512 - p.y * 100:0}), rüzgâr saati {wind.WindTime:0.0}, kare {frames}, Console hatası {errors}");
                Finish(ok ? "GEÇTİ" : "KALDI", ok);
            }
        }

        static Texture2D Shot(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var rq = new RenderPipeline.StandardRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(cam, rq);
            if (!tex || tex.width != w) tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        static void Finish(string msg, bool ok)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            video?.Close(); video = null;
            Directory.CreateDirectory(Dir);
            report.AppendLine("SONUÇ: " + msg);
            File.WriteAllText(Dir + "/playmode_test.txt", report.ToString());
            Debug.Log("[NarTest] " + report);
            EditorApplication.Exit(ok ? 0 : 6);
        }
    }
}
