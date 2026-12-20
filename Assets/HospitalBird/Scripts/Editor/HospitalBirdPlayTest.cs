using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoraHospitalBird.EditorTools
{
    /// <summary>
    /// Komut satırından Play Mode testi: sahneyi oynatır, kareleri ve aşama görüntülerini proje dışına kaydeder;
    /// ayak teması, gaga-pervaz teması, durum geçişlerinin sürekliliği ve Console hatalarını raporlar.
    /// </summary>
    [InitializeOnLoad]
    public static class HospitalBirdPlayTest
    {
        const string Key = "HospitalBird.PMT";
        const int Fps = 30;
        static int errors, lastFrame = -1, frames;
        static double started;
        static BinaryWriter video;
        static readonly StringBuilder report = new StringBuilder();
        static int lastIndex = -1;
        static float maxFootErr, maxJump, endAt = -1;
        static BirdPose prevPose; static bool hasPrev;
        static readonly List<string> stills = new List<string>();

        static HospitalBirdPlayTest() { if (SessionState.GetBool(Key, false)) Hook(); }

        public static void RunCommandLine()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + ".out", HospitalBirdSceneBuilder.Arg("-hbOut", Path.GetFullPath("../Nora-bird-preview-cikti")));
            EditorSceneManager.OpenScene(HospitalBirdSceneBuilder.ScenePath, OpenSceneMode.Single);
            Hook();
            EditorApplication.EnterPlaymode();
        }


        /// <summary>
        /// Play Mode'a girmeden, deterministik sekansı kare kare değerlendirip kaydeder (aynı ölçümler).
        /// Batch modunda oyun döngüsü ilerlemediğinde de çalışır.
        /// </summary>
        public static void RenderOfflineCommandLine()
        {
            int code = 0;
            try
            {
                SessionState.SetString(Key + ".out", HospitalBirdSceneBuilder.Arg("-hbOut", Path.GetFullPath("../Nora-bird-preview-cikti")));
                Application.logMessageReceived += Log;
                EditorSceneManager.OpenScene(HospitalBirdSceneBuilder.ScenePath, OpenSceneMode.Single);
                var seq = UnityEngine.Object.FindFirstObjectByType<BirdSequence>();
                foreach (var s in seq.steps) if (s is BirdForageStep f) f.Plan();
                offline = seq;
                for (int f = 0; ; f++)
                {
                    offlineTime = f / (float)Fps;
                    seq.SetTime(offlineTime);
                    lastFrame = -1;
                    if (!Step()) break;
                    if (f > Fps * 120) { Finish("ZAMAN AŞIMI", false); return; }
                }
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            if (code != 0) EditorApplication.Exit(code);
        }

        static BirdSequence offline; static float offlineTime;

        static void Hook()
        {
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
            started = EditorApplication.timeSinceStartup;
        }

        static void Log(string m, string s, LogType t)
        {
            if ((t == LogType.Error || t == LogType.Exception || t == LogType.Assert) && !(s != null && s.Contains("UnityEditor.Search"))) { errors++; report.AppendLine("CONSOLE " + t + ": " + m); }
        }

        static string Dir => SessionState.GetString(Key + ".out", ".");

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - started > 600) { Finish($"ZAMAN AŞIMI (kare {frames})", false); return; }
            if (!EditorApplication.isPlaying) return;
            if (Time.captureFramerate != Fps) Time.captureFramerate = Fps;
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            Step();
        }

        /// <summary>Bir kareyi ölçer ve kaydeder. Test bittiyse false döner.</summary>
        static bool Step()
        {
            var seq = offline ? offline : UnityEngine.Object.FindFirstObjectByType<BirdSequence>();
            if (!seq || !seq.rig) { Finish("Sahne nesneleri bulunamadı", false); return false; }
            var cam = Camera.main; var fit = cam.GetComponent<HospitalCameraFit>(); if (fit && fit.enabled) fit.enabled = false;
            cam.orthographicSize = 5.4f;
            float t = offline ? offlineTime : seq.Time;
            if (t < 0) return true;
            seq.rig.Apply(seq.rig.pose); // LateUpdate'ten önce de güncel olsun
            var pose = seq.rig.pose;

            if (seq.CurrentIndex != lastIndex)
            {
                report.AppendLine($"{t:0.00} sn: durum -> {(seq.Current ? seq.Current.GetType().Name : "-")}");
                lastIndex = seq.CurrentIndex;
            }
            // süreklilik: kareden kareye konum ve açı sıçraması
            if (hasPrev)
            {
                float jump = Vector2.Distance(pose.position, prevPose.position) * 100f;
                float aj = Mathf.Abs(pose.bodyAngle - prevPose.bodyAngle) + Mathf.Abs(pose.headAngle - prevPose.headAngle) * 0.5f;
                if (t > seq.startDelay + 0.05f) maxJump = Mathf.Max(maxJump, aj);
                if (jump > 40f) report.AppendLine($"UYARI {t:0.00} sn: konum sıçraması {jump:0} px");
            }
            prevPose = pose; hasPrev = true;
            // ayak teması: konmuş durumlarda tabanlar pervaz noktasının hizasında olmalı
            if (seq.Current && seq.Current.Grounded(seq.CurrentLocalTime))
            {
                float ground = seq.rig.transform.position.y;
                float e = Mathf.Max(Mathf.Abs(seq.rig.SoleNear.y - ground), Mathf.Abs(seq.rig.SoleFar.y - ground)) * 100f;
                maxFootErr = Mathf.Max(maxFootErr, e);
            }

            if (video == null)
            {
                Directory.CreateDirectory(Dir);
                video = new BinaryWriter(File.Create(Dir + "/frames.bin"));
                video.Write(Fps);
            }
            var j = HospitalBirdSceneBuilder.Shot(cam, 1280, 720).EncodeToJPG(92);
            video.Write(j.Length); video.Write(j); frames++;

            // aşama görüntüleri
            var flight = seq.steps.Find(s => s is BirdFlightStep); var land = seq.steps.Find(s => s is BirdLandingStep) as BirdLandingStep;
            var fold = seq.steps.Find(s => s is BirdWingFoldStep); var forage = seq.steps.Find(s => s is BirdForageStep) as BirdForageStep;
            var idle = seq.steps.Find(s => s is BirdIdleStep);
            var marks = new List<(string, float)>
            {
                ("2_ucus_a", seq.StartOf(flight) + flight.duration * 0.35f),
                ("2_ucus_b", seq.StartOf(flight) + flight.duration * 0.75f),
                ("3_inis_yaklasma", seq.StartOf(land) + land.duration * land.touchdown * 0.6f),
                ("3_inis_temas", seq.LandedAt + 0.1f),
                ("4_kanat_kapama", seq.StartOf(fold) + fold.duration * 0.45f),
                ("4_kanat_kapandi", seq.StartOf(fold) + fold.duration + 0.05f),
            };
            for (int i = 0; i < forage.PeckCount; i++) marks.Add(($"5_gagalama_{i + 1}", seq.StartOf(forage) + forage.ContactTime(i) + 0.02f));
            marks.Add(("6_bekleme", seq.StartOf(idle) + 3f));
            foreach (var (name, at) in marks)
                if (Mathf.Abs(t - at) < 0.5f / Fps && !stills.Contains(name))
                {
                    stills.Add(name);
                    File.WriteAllBytes(Dir + "/" + name + ".png", HospitalBirdSceneBuilder.Shot(cam, 1920, 1080).EncodeToPNG());
                    if (name.StartsWith("5_"))
                    {
                        Vector2 tip = seq.rig.beakTip.position;
                        report.AppendLine($"{name}: gaga ucu {tip.x * 100 + 960:0},{540 - tip.y * 100:0} px (pervaz {HospitalBirdSceneBuilder.SillFarY}..{HospitalBirdSceneBuilder.SillNearY})");
                    }
                }

            if (endAt < 0) endAt = seq.StartOf(idle) + 5f;
            if (t >= endAt)
            {
                bool ok = errors == 0 && maxFootErr < 3f && stills.Count == marks.Count;
                report.AppendLine($"Konma anı {seq.LandedAt:0.00} sn, bekleme başlangıcı {seq.StartOf(idle):0.00} sn, kare {frames}");
                report.AppendLine($"Ayak teması en büyük sapma: {maxFootErr:0.00} px (sınır 3 px)");
                report.AppendLine($"Kareler arası en büyük açı değişimi: {maxJump:0.0} derece");
                report.AppendLine($"Aşama görüntüleri: {stills.Count}/{marks.Count}, Console hatası: {errors}");
                Finish(ok ? "GEÇTİ" : "KALDI", ok);
                return false;
            }
            return true;
        }

        static void Finish(string msg, bool ok)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            video?.Close(); video = null;
            Directory.CreateDirectory(Dir);
            report.AppendLine("SONUÇ: " + msg);
            File.WriteAllText(Dir + "/playmode_test.txt", report.ToString());
            Debug.Log("[HospitalBirdTest] " + report);
            EditorApplication.Exit(ok ? 0 : 6);
        }
    }
}
