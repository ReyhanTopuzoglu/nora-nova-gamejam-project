using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoraHospitalBird.EditorTools
{
    /// <summary>Sesleri sahneye ekler (sahne yeniden kurulduğunda da otomatik eklenir) ve test için ses zaman çizelgesini yazar.</summary>
    [InitializeOnLoad]
    public static class HospitalBirdAudioSetup
    {
        const string AudioDir = "Assets/HospitalBird/Audio";
        static HospitalBirdAudioSetup() { HospitalBirdSceneBuilder.AfterBuildHook = AddToOpenScene; }

        static AudioClip Clip(string n)
        {
            string p = $"{AudioDir}/{n}.wav";
            var imp = AssetImporter.GetAtPath(p) as AudioImporter;
            if (imp)
            {
                var st = imp.defaultSampleSettings;
                bool longClip = n.StartsWith("HB_Amb");
                var want = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (st.loadType != want || imp.forceToMono != true)
                {
                    st.loadType = want; st.compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM; st.quality = 0.7f;
                    imp.defaultSampleSettings = st; imp.forceToMono = true; imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }

        static AudioClip[] Clips(params string[] n) => n.Select(Clip).Where(c => c).ToArray();

        public static void AddToOpenScene()
        {
            AssetDatabase.Refresh();
            var old = GameObject.Find("Audio"); if (old) Object.DestroyImmediate(old);
            var go = new GameObject("Audio");
            var a = go.AddComponent<HospitalBirdAudio>();
            a.sequence = Object.FindFirstObjectByType<BirdSequence>();
            a.roomTone = Clip("HB_Amb_Room"); a.monitorLoop = Clip("HB_Amb_Monitor");
            a.wingFlaps = Clips("HB_Wing_Flap_01", "HB_Wing_Flap_02", "HB_Wing_Flap_03", "HB_Wing_Flap_04");
            a.pecks = Clips("HB_Peck_01", "HB_Peck_02", "HB_Peck_03");
            a.birdCalls = Clips("HB_Bird_Call_01", "HB_Bird_Call_02");
            a.hospitalEvents = Clips("HB_Hosp_Steps", "HB_Hosp_Chime", "HB_Hosp_Door", "HB_Hosp_Cart", "HB_Hosp_Steps", "HB_Hosp_Door");
            a.wingFold = Clip("HB_Wing_Fold"); a.landTap = Clip("HB_Land_Tap");
            Debug.Log("[HospitalBird] Sesler sahneye eklendi.");
        }

        [MenuItem("Tools/Nora/Hastane Kuşu/Sesleri sahneye ekle")]
        public static void AddMenu()
        {
            EditorSceneManager.OpenScene(HospitalBirdSceneBuilder.ScenePath, OpenSceneMode.Single);
            AddToOpenScene();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        public static void AddCommandLine()
        {
            try { AddMenu(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>-hbOut klasörüne audio_events.txt yazar (önizleme miksajı ve test için) ve kontrolleri yapar.</summary>
        public static void DumpScheduleCommandLine()
        {
            int code = 0;
            try
            {
                string outDir = HospitalBirdSceneBuilder.Arg("-hbOut", Path.GetFullPath("../Nora-bird-preview-cikti"));
                EditorSceneManager.OpenScene(HospitalBirdSceneBuilder.ScenePath, OpenSceneMode.Single);
                var a = Object.FindFirstObjectByType<HospitalBirdAudio>();
                var seq = a.sequence;
                foreach (var s in seq.steps) if (s is BirdForageStep f) f.Plan();
                var list = a.BuildSchedule(30f);
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("VOL\troom\t" + a.roomVolume.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\tmonitor\t" + a.monitorVolume.ToString(System.Globalization.CultureInfo.InvariantCulture));
                foreach (var c in list) sb.AppendLine(c.ToString() + "\t" + a.GroupVolume(c.group).ToString(System.Globalization.CultureInfo.InvariantCulture));
                File.WriteAllText(Path.Combine(outDir, "audio_events.txt"), sb.ToString());
                int flaps = list.Count(c => c.group == HospitalBirdAudio.Group.Wing);
                int missing = list.Count(c => string.IsNullOrEmpty(c.clip));
                var forage = seq.steps.Find(s => s is BirdForageStep) as BirdForageStep;
                int pecks = list.Count(c => c.group == HospitalBirdAudio.Group.Peck);
                string rep = $"Ses: kanat vuruşu {flaps}, gagalama tıkı {pecks}/{forage.PeckCount}, ötüş {list.Count(c => c.group == HospitalBirdAudio.Group.Call)}, hastane {list.Count(c => c.group == HospitalBirdAudio.Group.Hospital)} (30 sn), eksik klip {missing}, oda döngüsü {(a.roomTone ? "var" : "YOK")}, monitör {(a.monitorLoop ? "var" : "YOK")}";
                File.WriteAllText(Path.Combine(outDir, "audio_test.txt"), rep + "\nSONUÇ: " + (missing == 0 && pecks == forage.PeckCount && flaps > 4 && a.roomTone ? "GEÇTİ" : "KALDI"));
                Debug.Log(rep);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
