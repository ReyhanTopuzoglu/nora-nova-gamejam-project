using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NovaCesme.EditorTools
{
    /// <summary>
    /// Komut satırından Play Mode testi (1920x1080, 30 kare/sn, sabit kare zamanı):
    /// kareleri ve aşama görüntülerini proje dışına kaydeder; baloncukların çeşmeye değip değmediğini,
    /// kareler arası sıçramaları, görünür alanda yeniden doğma olup olmadığını, yazının tamamlanıp sabit kaldığını
    /// ve Console hatalarını raporlar.
    /// </summary>
    [InitializeOnLoad]
    public static class NovaPlayModeTest
    {
        const string Key = "NovaCesme.PMT";
        const int Fps = 30, VW = 1920, VH = 1080;
        static float Duration => float.Parse(SessionState.GetString(Key + ".dur", "32"), CultureInfo.InvariantCulture);
        static int errors, lastFrame = -1, frames, fountainHits, visibleRespawns;
        static bool recording;
        static readonly System.Collections.Generic.List<float> pcm = new System.Collections.Generic.List<float>();
        static readonly System.Collections.Generic.List<(string n, float t)> soundLog = new System.Collections.Generic.List<(string, float)>();
        static float maxStepPx, maxLetterChange;
        static double started;
        static Texture2D tex;
        static BinaryWriter video;
        static StreamWriter csv;
        static readonly StringBuilder report = new StringBuilder();
        static Vector2[] prev;
        static float[] prevA;
        static Color32[] letterSnap;

        static NovaPlayModeTest() { if (SessionState.GetBool(Key, false)) Hook(); }

        public static void RunCommandLine()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + ".out", NovaSceneBuilder.Arg("-novaOut", Path.GetFullPath("../Nova-cesme-preview-cikti")));
            SessionState.SetString(Key + ".dur", NovaSceneBuilder.Arg("-novaDur", "32"));
            EditorSceneManager.OpenScene(NovaSceneBuilder.ScenePath, OpenSceneMode.Single);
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
            if ((t == LogType.Error || t == LogType.Exception || t == LogType.Assert) && !(s != null && s.Contains("UnityEditor.Search")))
            { errors++; report.AppendLine("CONSOLE " + t + ": " + m); }
        }

        static string Dir => SessionState.GetString(Key + ".out", ".");

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - started > 1500) { Finish($"ZAMAN AŞIMI (kare {frames})", false); return; }
            if (!EditorApplication.isPlaying) return;
            if (Time.captureFramerate != Fps) Time.captureFramerate = Fps;
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;

            var field = UnityEngine.Object.FindFirstObjectByType<NovaBubbleField>();
            var ins = UnityEngine.Object.FindFirstObjectByType<NovaInscription>();
            var cam = Camera.main;
            if (!field || !ins || !cam) { Finish("Sahne nesneleri bulunamadı", false); return; }
            cam.aspect = VW / (float)VH;
            var fit = cam.GetComponent<NovaCameraFit>();
            cam.orthographicSize = Mathf.Max(fit.imageSize.y * 0.5f, fit.imageSize.x * 0.5f / cam.aspect);
            float t = frames / (float)Fps;

            if (video == null)
            {
                Directory.CreateDirectory(Dir);
                video = new BinaryWriter(File.Create(Dir + "/frames.bin")); video.Write(Fps);
                csv = new StreamWriter(Dir + "/bubbles_frames.csv"); csv.WriteLine("t,i,x,y,r,exactA,cleanA");
                int n = field.bubbles.Count; prev = new Vector2[n]; prevA = new float[n];
                var au = UnityEngine.Object.FindFirstObjectByType<NovaFountainAudio>();
                if (au) { au.Played += (n2, t2) => soundLog.Add((n2, frames / (float)Fps)); AudioRenderer.Start(); recording = true; }
                report.AppendLine($"Sahne: {field.bubbles.Count} baloncuk ({field.bubbles.Count(b => b.fromIllustration)} görseldeki, {field.bubbles.Count(b => !b.fromIllustration)} sonradan giren), ParticleSystem sayısı {UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length}, SpriteRenderer sayısı {UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length}");
            }

            // baloncuk ölçümleri (görsel pikseli)
            float viewHalfW = cam.orthographicSize * cam.aspect * NovaImage.PPU;
            for (int i = 0; i < field.bubbles.Count; i++)
            {
                var b = field.bubbles[i];
                var p = NovaImage.ToPixel(b.transform.localPosition);
                float ea = b.exact ? (b.exact.enabled ? b.exact.color.a : 0f) : 0f, ca = b.clean ? b.clean.color.a : 0f;
                bool vis = ea + ca > 0.01f;
                bool inView = p.y + b.radiusPx > 0 && p.y - b.radiusPx < NovaImage.Height && Mathf.Abs(p.x - NovaImage.Width * 0.5f) - b.radiusPx < viewHalfW;
                if (vis && NovaBubbleField.TouchesFountain(p, b.radiusPx)) fountainHits++;
                if (frames > 0)
                {
                    float step = (p - prev[i]).magnitude;
                    if (step > 40f) { if (inView || Visible(prev[i], b.radiusPx, viewHalfW)) visibleRespawns++; }
                    else maxStepPx = Mathf.Max(maxStepPx, step);
                }
                prev[i] = p; prevA[i] = ea + ca;
                if (frames % 3 == 0) csv.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.000},{1},{2:0.0},{3:0.0},{4:0},{5:0.000},{6:0.000}", t, i, p.x, p.y, b.radiusPx, ea, ca));
            }

            var shot = Shot(cam, VW, VH);
            var j = shot.EncodeToJPG(90);
            video.Write(j.Length); video.Write(j);

            foreach (float s in new[] { 0f, 2.5f, 4.0f, 5.0f, 6.5f, 10f, 20f })
                if (Mathf.Abs(t - s) < 0.5f / Fps) File.WriteAllBytes(Dir + "/kare_" + s.ToString("00.0", CultureInfo.InvariantCulture) + "sn.png", shot.EncodeToPNG());

            // yazı tamamlandıktan sonra kitabe bölgesi kareden kareye değişmemeli (sabit kalmalı)
            if (ins.IsComplete)
            {
                var a = NovaImage.ToWorld(680, 400); var c = NovaImage.ToWorld(842, 474);
                var lo = cam.WorldToViewportPoint(new Vector3(a.x, c.y)); var hi = cam.WorldToViewportPoint(new Vector3(c.x, a.y));
                int x0 = (int)(lo.x * VW), y0 = (int)(lo.y * VH), x1 = (int)(hi.x * VW), y1 = (int)(hi.y * VH);
                var px = shot.GetPixels32();
                var snap = new Color32[(x1 - x0) * (y1 - y0)];
                int k = 0;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) snap[k++] = px[y * VW + x];
                if (letterSnap != null && letterSnap.Length == snap.Length)
                {
                    float d = 0; for (int q = 0; q < snap.Length; q++) d = Mathf.Max(d, Mathf.Abs(snap[q].r - letterSnap[q].r) + Mathf.Abs(snap[q].g - letterSnap[q].g) + Mathf.Abs(snap[q].b - letterSnap[q].b));
                    maxLetterChange = Mathf.Max(maxLetterChange, d);
                }
                letterSnap = snap;
            }

            if (recording)
            {
                int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, ns = AudioRenderer.GetSampleCountForCaptureFrame();
                using (var buf = new Unity.Collections.NativeArray<float>(ns * ch, Unity.Collections.Allocator.Temp))
                {
                    AudioRenderer.Render(buf);
                    if (ch == 2) pcm.AddRange(buf.ToArray()); else foreach (var v in buf) { pcm.Add(v); pcm.Add(v); }
                }
            }
            frames++;
            if (frames % 60 == 0) Debug.Log($"[NovaTest] kare {frames}, zaman {t:0.0} sn");
            if (t >= Duration)
            {
                File.WriteAllBytes(Dir + "/kare_son.png", shot.EncodeToPNG());
                bool insOk = ins.IsComplete && ins.letters.All(l => l.enabled && l.color.r >= 0.999f);
                bool ok = errors == 0 && fountainHits == 0 && visibleRespawns == 0 && insOk && maxLetterChange <= 3f && maxStepPx < 6f;
                report.AppendLine($"Süre {t:0.0} sn, {frames} kare, 1920x1080 (16:9)");
                report.AppendLine($"Baloncuk–çeşme teması (görünür kare x baloncuk): {fountainHits}");
                report.AppendLine($"Görünür alanda yeniden doğma / sıçrama: {visibleRespawns}");
                report.AppendLine($"Bir karede en büyük baloncuk adımı: {maxStepPx:0.00} px (görsel pikseli)");
                report.AppendLine($"NOVA tamamlandı: {(insOk ? "evet" : "hayır")} ({ins.End:0.0}. sn), sonrasında kitabede en büyük kare farkı: {maxLetterChange:0} / 765");
                if (recording) ok &= AudioReport(ins);
                report.AppendLine($"Console hatası: {errors}");
                Finish(ok ? "GEÇTİ" : "KALDI", ok);
            }
        }

        /// <summary>Ses kaydını yazar ve denetler: olay zamanları, suyun kesintisizliği, kırpılma.</summary>
        static bool AudioReport(NovaInscription ins)
        {
            AudioRenderer.Stop(); recording = false;
            int sr = AudioSettings.outputSampleRate;
            WriteWav(Dir + "/NovaCesmesi_ses.wav", sr);
            bool ok = true;
            void Check(bool c, string m) { report.AppendLine((c ? "  ✓ " : "  ✗ ") + m); ok &= c; }
            report.AppendLine("Ses olayları: " + string.Join(", ", soundLog.Select(s => $"{s.n} @ {s.t:0.00}")));
            var glow = soundLog.Where(s => s.n == "ışık").ToList();
            Check(glow.Count == 1 && Mathf.Abs(glow[0].t - ins.startDelay) < 0.1f, $"Işık sesi yazı ışığıyla birlikte ({ins.startDelay:0.0} sn)");
            for (int i = 0; i < 4; i++)
            {
                float want = ins.startDelay + ins.lettersStart + ins.letterStagger * i;
                var l = soundLog.Where(s => s.n == "harf " + "NOVA"[i]).ToList();
                Check(l.Count == 1 && Mathf.Abs(l[0].t - want) < 0.1f, $"'{"NOVA"[i]}' sesi harf belirirken ({want:0.00} sn), bir kez");
            }
            Check(soundLog.All(s => !(s.n == "ışık" || s.n.StartsWith("harf")) || s.t < ins.End), "Yazı tamamlandıktan sonra yazı sesi yok");
            int drips = soundLog.Count(s => s.n == "damla");
            Check(drips >= 6 && drips <= 20, $"Taşma damlası seyrek: {drips} kez / {Duration:0} sn");
            // su kesintisiz: 1,5. sn'den sonra her 0,25 sn'lik pencerede ses var
            float minDb = 0f, peak = 0f;
            int win = sr / 4;
            for (int w0 = (int)(1.6f * sr); (w0 + win) * 2 <= pcm.Count; w0 += win)
            {
                double s = 0; for (int i = w0 * 2; i < (w0 + win) * 2; i++) s += pcm[i] * pcm[i];
                minDb = Mathf.Min(minDb, 10f * Mathf.Log10((float)(s / (win * 2)) + 1e-12f));
            }
            foreach (var v in pcm) peak = Mathf.Max(peak, Mathf.Abs(v));
            Check(minDb > -45f, $"Su sesi baştan sona kesintisiz (en sessiz 0,25 sn pencere {minDb:0.0} dB)");
            Check(peak < 0.95f, $"Kırpılma yok (tepe {peak:0.00})");
            report.AppendLine($"Ses kaydı {pcm.Count / 2f / sr:0.0} sn, {sr} Hz");
            return ok;
        }

        static void WriteWav(string path, int sr)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = pcm.Count * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var v in pcm) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
            }
        }

        static bool Visible(Vector2 p, float r, float halfW) => p.y + r > 0 && p.y - r < NovaImage.Height && Mathf.Abs(p.x - NovaImage.Width * 0.5f) - r < halfW;

        public static Texture2D Shot(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var rq = new RenderPipeline.StandardRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(cam, rq);
            if (!tex || tex.width != w || tex.height != h) tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prevRT = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
            RenderTexture.active = prevRT; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        static void Finish(string msg, bool ok)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            video?.Close(); video = null; csv?.Close(); csv = null;
            Directory.CreateDirectory(Dir);
            report.AppendLine("SONUÇ: " + msg);
            File.WriteAllText(Dir + "/playmode_test.txt", report.ToString());
            Debug.Log("[NovaTest] " + report);
            EditorApplication.Exit(ok ? 0 : 6);
        }
    }
}
