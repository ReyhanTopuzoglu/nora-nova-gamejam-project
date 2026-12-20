using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NovaCesme.EditorTools
{
    /// <summary>Nova Çeşmesi seslerini içe aktarır ve sahneye "Audio" nesnesi olarak ekler (varsa yeniler).</summary>
    public static class NovaAudioSetup
    {
        const string Dir = "Assets/NovaCesme/Audio";

        [MenuItem("Tools/Nova Çeşmesi/Sesleri sahneye ekle")]
        public static void Menu()
        {
            if (EditorSceneManager.GetActiveScene().path != NovaSceneBuilder.ScenePath)
                EditorSceneManager.OpenScene(NovaSceneBuilder.ScenePath, OpenSceneMode.Single);
            AddToOpenScene();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        public static void CommandLine()
        {
            int code = 0;
            try { Menu(); AssetDatabase.SaveAssets(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void AddToOpenScene()
        {
            AssetDatabase.Refresh();
            var water = Clip("Nova_Water_Stream_Loop", true);
            var drips = new[] { Clip("Nova_Water_Drip_01"), Clip("Nova_Water_Drip_02"), Clip("Nova_Water_Drip_03") };
            var swell = Clip("Nova_Inscription_Swell");
            var letters = new[] { Clip("Nova_Inscription_Letter_1"), Clip("Nova_Inscription_Letter_2"), Clip("Nova_Inscription_Letter_3"), Clip("Nova_Inscription_Letter_4") };

            var old = GameObject.Find("Audio");
            if (old) UnityEngine.Object.DestroyImmediate(old);
            var go = new GameObject("Audio");
            var a = go.AddComponent<NovaFountainAudio>();
            a.inscription = UnityEngine.Object.FindFirstObjectByType<NovaInscription>();
            a.overflow = UnityEngine.Object.FindFirstObjectByType<NovaOverflowDrips>();
            a.waterLoop = water; a.drips = drips; a.swell = swell; a.letters = letters;
            var cam = Camera.main;
            if (cam && !cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[NovaCesme] Sesler sahneye eklendi.");
        }

        static AudioClip Clip(string name, bool loop = false)
        {
            string path = Dir + "/" + name + ".wav";
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            if (!imp) throw new Exception("Ses bulunamadı: " + path);
            var s = imp.defaultSampleSettings;
            // döngü PCM: sıkıştırma kaynaklı döngü noktası tıkırtısı olmasın
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = loop ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
