using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NarAgaci.EditorTools
{
    /// <summary>
    /// NarAgaci sahnesine ses nesnelerini ekler. Var olan ağaç, rüzgâr ve nar bileşenlerinin ayarlarına dokunmaz;
    /// yalnızca "Audio" nesnesini ve düşen nara AudioSource + NarFruitAudio ekler. Tekrar çalıştırmak güvenlidir.
    /// </summary>
    public static class NarAudioSetup
    {
        const string Dir = "Assets/NarAgaci/Audio";

        public static void SetupCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(NarSceneBuilder.ScenePath, OpenSceneMode.Single);
                AddToOpenScene();
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nar Ağacı/Sesleri sahneye ekle")]
        public static void Menu()
        {
            AddToOpenScene();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        public static void AddToOpenScene()
        {
            ImportLoop(Dir + "/Nar_Wind_Bed.wav"); ImportLoop(Dir + "/Nar_Wind_Leaves.wav");
            ImportSfx(Dir + "/Nar_Detach_Rustle.wav"); ImportSfx(Dir + "/Nar_Impact_Thud.wav"); ImportSfx(Dir + "/Nar_Bounce_Soft.wav");

            var wind = UnityEngine.Object.FindFirstObjectByType<NarWindController>();
            var drop = UnityEngine.Object.FindFirstObjectByType<PomegranateDrop>();
            if (!wind || !drop) throw new Exception("Sahnede Wind veya FallingPomegranate bulunamadı.");

            var old = GameObject.Find("Audio");
            if (old) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("Audio");
            var wa = root.AddComponent<NarWindAudio>();
            wa.wind = wind;
            wa.bedSource = Loop(root.transform, "Wind_Bed", Clip("Nar_Wind_Bed"), true);
            wa.leavesSource = Loop(root.transform, "Wind_Leaves", Clip("Nar_Wind_Leaves"), false);

            var fruit = drop.gameObject;
            var fa = fruit.GetComponent<NarFruitAudio>(); if (!fa) fa = fruit.AddComponent<NarFruitAudio>();
            var src = fruit.GetComponent<AudioSource>(); if (!src) src = fruit.AddComponent<AudioSource>();
            Setup(src); src.loop = false; src.priority = 32;
            fa.source = src;
            fa.detachClip = Clip("Nar_Detach_Rustle"); fa.impactClip = Clip("Nar_Impact_Thud"); fa.bounceClip = Clip("Nar_Bounce_Soft");
            AddBirds(root.transform);
            Debug.Log("[NarAgaci] Sesler sahneye eklendi.");
        }

        /// <summary>Var olan Audio nesnesine yalnızca kuşları ekler; diğer ses ayarlarına dokunmaz.</summary>
        public static void BirdsCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(NarSceneBuilder.ScenePath, OpenSceneMode.Single);
                var root = GameObject.Find("Audio");
                if (!root) throw new Exception("Audio nesnesi bulunamadı.");
                AddBirds(root.transform);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nar Ağacı/Kuş seslerini ekle")]
        public static void BirdsMenu()
        {
            var root = GameObject.Find("Audio");
            if (!root) { Debug.LogError("[NarAgaci] Önce Audio nesnesi gerekli (Sesleri sahneye ekle)."); return; }
            AddBirds(root.transform);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        static void AddBirds(Transform root)
        {
            var clips = new AudioClip[6];
            for (int i = 0; i < clips.Length; i++) { var p = Dir + $"/Nar_Bird_{i + 1:00}.wav"; ImportSfx(p); clips[i] = Clip($"Nar_Bird_{i + 1:00}"); }
            var old = root.Find("Birds");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Birds"); go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>(); Setup(s); s.loop = false; s.priority = 160;
            var b = go.AddComponent<NarBirdAudio>(); b.source = s; b.clips = clips;
        }

        static AudioSource Loop(Transform parent, string name, AudioClip clip, bool lowPass)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>(); Setup(s);
            s.clip = clip; s.loop = true; s.volume = 0f; s.priority = 64;
            if (lowPass) { var f = go.AddComponent<AudioLowPassFilter>(); f.cutoffFrequency = 1200f; f.lowpassResonanceQ = 1f; }
            return s;
        }

        static void Setup(AudioSource s)
        {
            s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.reverbZoneMix = 0f;
        }

        static AudioClip Clip(string n)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + "/" + n + ".wav");
            if (!c) throw new Exception("Ses bulunamadı: " + n);
            return c;
        }

        static void ImportLoop(string path)
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(path);
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f;
            ai.defaultSampleSettings = s; ai.loadInBackground = false; ai.SaveAndReimport();
        }

        static void ImportSfx(string path)
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(path);
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.PCM;
            ai.defaultSampleSettings = s; ai.SaveAndReimport();
        }
    }
}
