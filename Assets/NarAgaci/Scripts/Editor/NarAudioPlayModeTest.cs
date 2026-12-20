using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.LowLevel;

namespace NarAgaci.EditorTools
{
    /// <summary>
    /// Play Mode ses testi: Unity'nin gerçek ses çıkışını AudioRenderer ile kaydeder (mix.wav), ses olaylarını narın
    /// durum değişimleriyle karşılaştırır, sonra narı sıfırlayıp ikinci kez düşürerek tekrar oynatmayı dener.
    /// Komut satırı: -executeMethod NarAgaci.EditorTools.NarAudioPlayModeTest.RunCommandLine -narOut &lt;klasör&gt;
    /// </summary>
    [InitializeOnLoad]
    public static class NarAudioPlayModeTest
    {
        const string Key = "NarAgaci.AudioPMT";
        const int Fps = 30;
        struct Marker { }

        static int errors, failures, frames;
        static bool running, loopsAlways = true, replayStarted;
        static float replayAt = -1f, endAt = -1f, minVol = 9f, maxVol = 0f;
        static double began;
        static readonly List<float> pcm = new List<float>();
        static readonly List<(string name, float t)> sounds = new List<(string, float)>();
        static readonly List<(PomegranateDrop.State s, float t)> states = new List<(PomegranateDrop.State, float)>();
        static readonly StringBuilder sb = new StringBuilder();
        static readonly List<(int i, float t)> birdLog = new List<(int, float)>();
        static PomegranateDrop drop; static NarWindAudio wa; static NarFruitAudio fa;
        static PomegranateDrop.State last;

        static NarAudioPlayModeTest() { if (SessionState.GetBool(Key, false)) Hook(); }

        public static void RunCommandLine()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-narOut");
            SessionState.SetString(Key + ".out", i >= 0 ? a[i + 1] : Path.GetFullPath("../Nar-ses-test")); SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene(NarSceneBuilder.ScenePath, OpenSceneMode.Single);
            Hook(); EditorApplication.EnterPlaymode();
        }

        static void Hook()
        {
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log; began = EditorApplication.timeSinceStartup;
        }

        static void Log(string m, string s, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; sb.AppendLine("CONSOLE " + t + ": " + m); }
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - began > 400) { Check(false, "Zaman aşımı"); Finish(); return; }
            if (!EditorApplication.isPlaying || running) return;
            drop = UnityEngine.Object.FindFirstObjectByType<PomegranateDrop>();
            wa = UnityEngine.Object.FindFirstObjectByType<NarWindAudio>();
            fa = drop ? drop.GetComponent<NarFruitAudio>() : null;
            if (!drop || !wa || !fa) return;
            running = true; Time.captureFramerate = Fps; last = drop.CurrentState;
            fa.Played += (n, t) => sounds.Add((n, t));
            var birds = UnityEngine.Object.FindFirstObjectByType<NarBirdAudio>();
            if (birds) birds.Played += (i, t) => birdLog.Add((i, t));
            var loop = PlayerLoop.GetCurrentPlayerLoop(); var list = loop.subSystemList.ToList();
            list.Add(new PlayerLoopSystem { type = typeof(Marker), updateDelegate = Frame }); loop.subSystemList = list.ToArray(); PlayerLoop.SetPlayerLoop(loop);
            AudioRenderer.Start();
        }

        static void Frame()
        {
            if (!running || !drop) return;
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, n = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var buf = new NativeArray<float>(n * ch, Allocator.Temp)) { AudioRenderer.Render(buf); pcm.AddRange(ch == 2 ? buf.ToArray() : buf.SelectMany(x => new[] { x, x }).ToArray()); }
            frames++;
            float t = Time.time;
            if (drop.CurrentState != last) { states.Add((drop.CurrentState, t)); last = drop.CurrentState; }
            if (t > 0.2f && (!wa.bedSource.isPlaying || !wa.leavesSource.isPlaying)) loopsAlways = false;
            if (t > 2.5f && !replayStarted) { minVol = Mathf.Min(minVol, wa.bedSource.volume + wa.leavesSource.volume); maxVol = Mathf.Max(maxVol, wa.bedSource.volume + wa.leavesSource.volume); }

            // İlk düşüş bitince narı sıfırla ve yeniden düşür (tekrar oynatma testi).
            var rest = states.Where(s => s.s == PomegranateDrop.State.Resting).ToList();
            if (!replayStarted && rest.Count == 1 && t > rest[0].t + 2.5f) { replayStarted = true; replayAt = t; drop.ResetFruit(); drop.DropNow(); }
            if (rest.Count == 2 && endAt < 0f) endAt = rest[1].t + 2f;
            if ((endAt > 0f && t >= endAt) || t > 40f) Report();
        }

        static float Rms(float a, float b)
        {
            int sr = AudioSettings.outputSampleRate, i0 = (int)(a * sr) * 2, i1 = Mathf.Min(pcm.Count, (int)(b * sr) * 2); double s = 0;
            for (int i = i0; i < i1; i++) s += pcm[i] * pcm[i];
            return i1 > i0 ? 10f * Mathf.Log10((float)(s / (i1 - i0)) + 1e-12f) : -120f;
        }

        static void Check(bool ok, string m) { if (!ok) failures++; sb.AppendLine((ok ? "[OK]    " : "[KALDI] ") + m); }

        static void Report()
        {
            running = false;
            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
            float T(PomegranateDrop.State s, int k) { var l = states.Where(x => x.s == s).ToList(); return l.Count > k ? l[k].t : -1f; }
            float dt = 1f / Fps + 0.001f;
            sb.AppendLine("Durumlar: " + string.Join(", ", states.Select(s => s.s + " " + F(s.t))));
            sb.AppendLine("Sesler:   " + string.Join(", ", sounds.Select(s => s.name + " " + F(s.t))));
            float d1 = T(PomegranateDrop.State.Falling, 0), l1 = T(PomegranateDrop.State.Rolling, 0), r1 = T(PomegranateDrop.State.Resting, 0);
            Check(Mathf.Abs(d1 - 7.70f) < 0.02f && Mathf.Abs(l1 - 8.27f) < 0.02f && Mathf.Abs(r1 - 11.37f) < 0.02f,
                $"Nar zamanlaması önceki testle aynı (kopma {F(d1)}, yere değme {F(l1)}, durma {F(r1)} sn; önce 7.70 / 8.27 / 11.37)");
            for (int k = 0; k < 2; k++)
            {
                float d = T(PomegranateDrop.State.Falling, k), l = T(PomegranateDrop.State.Rolling, k), r = T(PomegranateDrop.State.Resting, k);
                float from = k == 0 ? 0f : replayAt, to = k == 0 ? replayAt : 999f;
                var s = sounds.Where(x => x.t >= from && x.t < to).ToList();
                string tag = k == 0 ? "1. düşüş" : "2. düşüş (sıfırla + tekrar)";
                var det = s.Where(x => x.name == "ayrılma").ToList(); var imp = s.Where(x => x.name == "çarpma").ToList(); var bnc = s.Where(x => x.name == "sekme").ToList();
                Check(det.Count == 1 && Mathf.Abs(det[0].t - d) <= dt, $"{tag}: ayrılma sesi bir kez, koptuğu karede ({(det.Count > 0 ? F(det[0].t) : "-")} / {F(d)} sn)");
                Check(imp.Count == 1 && Mathf.Abs(imp[0].t - l) <= dt, $"{tag}: çarpma sesi bir kez, yere değdiği karede ({(imp.Count > 0 ? F(imp[0].t) : "-")} / {F(l)} sn)");
                Check(bnc.Count <= 1 && bnc.All(x => x.t > l && x.t < r), $"{tag}: sekme sesi en çok bir kez, yere değme ile durma arasında ({(bnc.Count > 0 ? F(bnc[0].t) : "yok")})");
                Check(s.All(x => x.t >= d - dt && x.t <= r), $"{tag}: kopmadan önce ve durduktan sonra ses yok");
            }
            sb.AppendLine("Kuşlar:   " + string.Join(", ", birdLog.Select(b => "öbek " + (b.i + 1) + " @ " + F(b.t))));
            Check(birdLog.Count >= 1 && birdLog.Count <= 5 && birdLog[0].t >= 3.9f, $"Kuş cıvıltıları seyrek ({birdLog.Count} kez / {F(pcm.Count / 2f / AudioSettings.outputSampleRate)} sn), ilki {(birdLog.Count > 0 ? F(birdLog[0].t) : "-")} sn");
            Check(loopsAlways, "Rüzgâr döngüleri (gövde + yaprak) baştan sona kesintisiz çaldı");
            Check(maxVol > minVol * 1.25f && minVol > 0.1f, $"Rüzgâr sesi esintiyle hafifçe yoğunlaşıyor (toplam volume {F(minVol)} - {F(maxVol)})");
            float peak = 0f; foreach (var x in pcm) peak = Mathf.Max(peak, Mathf.Abs(x));
            Check(peak < 0.8f && peak > 0.05f, $"Kırpılma yok, en yüksek tepe {F(20f * Mathf.Log10(peak))} dBFS");
            float windRms = Rms(4f, 7f), impRms = Rms(l1, l1 + 0.12f);
            Check(impRms > windRms + 3f && impRms < windRms + 25f, $"Çarpma sesi rüzgârın üstünde duyulur ama bastırmaz (rüzgâr {F(windRms)} dB, çarpma {F(impRms)} dB)");
            Check(errors == 0, $"Console hatası: {errors}");
            sb.AppendLine($"Kayıt {F(pcm.Count / 2f / AudioSettings.outputSampleRate)} sn, {AudioSettings.outputSampleRate} Hz. SONUÇ: " + (failures == 0 ? "GEÇTİ" : failures + " KONTROL KALDI"));
            Finish();
        }

        static void Finish()
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            var dir = SessionState.GetString(Key + ".out", "."); Directory.CreateDirectory(dir);
            if (pcm.Count > 0) WriteWav(dir + "/mix.wav");
            File.WriteAllText(dir + "/ses_testi.txt", sb.ToString());
            Debug.Log("[NarAudioTest]\n" + sb);
            EditorApplication.Exit(failures == 0 ? 0 : 6);
        }

        static void WriteWav(string path)
        {
            int sr = AudioSettings.outputSampleRate;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = pcm.Count * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var x in pcm) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(x * 32767f), -32768, 32767));
            }
        }
    }
}
