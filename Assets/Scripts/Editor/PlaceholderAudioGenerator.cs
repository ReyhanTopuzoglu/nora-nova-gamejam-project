using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PocketWatch.EditorTools
{
    /// <summary>
    /// GEÇİCİ tik/tak sesleri üretir (sentezlenmiş kısa metalik tıklamalar, 44.1 kHz, 16-bit mono WAV).
    /// Gerçek kayıtlarla değiştirmek için aynı klasöre kendi dosyanızı koyup TickTockAudio'ya atayın.
    /// Dosya zaten varsa üzerine yazılmaz.
    /// </summary>
    internal static class PlaceholderAudioGenerator
    {
        const int SampleRate = 44100;

        public static AudioClip Tick(string dir) => Ensure($"{dir}/PH_SFX_Tick.wav", 3400f, 5200f, 0.012f, 1.0f, 11);
        public static AudioClip Tock(string dir) => Ensure($"{dir}/PH_SFX_Tock.wav", 2300f, 3600f, 0.016f, 0.85f, 23);

        static AudioClip Ensure(string path, float f1, float f2, float decay, float gain, int seed)
        {
            if (!File.Exists(path))
            {
                WriteWav(path, Synthesize(f1, f2, decay, gain, seed));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad; // kısa SFX: gecikmesiz çalma
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static float[] Synthesize(float f1, float f2, float decay, float gain, int seed)
        {
            int length = (int)(SampleRate * 0.08f);
            var data = new float[length];
            var rng = new System.Random(seed); // sabit tohum: her seferinde aynı ses
            float peak = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t / 0.0015f) * 0.6f;
                float body = Mathf.Sin(2f * Mathf.PI * f1 * t) * Mathf.Exp(-t / decay) * 0.5f;
                float ring = Mathf.Sin(2f * Mathf.PI * f2 * t) * Mathf.Exp(-t / (decay * 0.5f)) * 0.25f;
                data[i] = noise + body + ring;
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float norm = peak > 0f ? 0.8f * gain / peak : gain;
            for (int i = 0; i < length; i++) data[i] *= norm;
            return data;
        }

        static void WriteWav(string path, float[] samples)
        {
            using var stream = new FileStream(path, FileMode.CreateNew);
            using var w = new BinaryWriter(stream);
            int dataBytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);          // PCM
            w.Write((short)1);          // mono
            w.Write(SampleRate);
            w.Write(SampleRate * 2);    // byte rate
            w.Write((short)2);          // block align
            w.Write((short)16);         // bits
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(dataBytes);
            foreach (float s in samples) w.Write((short)Mathf.Clamp(s * short.MaxValue, short.MinValue, short.MaxValue));
        }
    }
}
