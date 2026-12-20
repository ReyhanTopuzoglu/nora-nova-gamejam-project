using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>ogg ve mp3 kayıtları wav'a çevirir (bilgisayarda ffmpeg yok); kesme işini Tools/VNAudio betikleri yapar. Komut: -girdi klasör</summary>
    public static class VNSesCozucu
    {
        public static void RunCommandLine()
        {
            var a = Environment.GetCommandLineArgs(); string klasor = a[Array.IndexOf(a, "-girdi") + 1]; const string gecici = "Assets/NoraVN/_SesGecici"; Directory.CreateDirectory(gecici);
            try
            {
                foreach (var f in Directory.GetFiles(klasor)) if (f.EndsWith(".ogg") || f.EndsWith(".mp3")) File.Copy(f, gecici + "/" + Path.GetFileName(f), true);
                AssetDatabase.Refresh();
                foreach (var f in Directory.GetFiles(gecici))
                {
                    if (f.EndsWith(".meta")) continue; string y = f.Replace('\\', '/'); var im = (AudioImporter)AssetImporter.GetAtPath(y); var s = im.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.PCM; s.preloadAudioData = true; im.defaultSampleSettings = s; im.SaveAndReimport();
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>(y); c.LoadAudioData(); var d = new float[c.samples * c.channels]; if (!c.GetData(d, 0)) throw new Exception("Çözülemedi: " + f);
                    using (var w = new BinaryWriter(File.Create(Path.Combine(klasor, Path.GetFileNameWithoutExtension(f) + ".wav"))))
                    {
                        int n = d.Length * 2; w.Write(0x46464952); w.Write(36 + n); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)c.channels); w.Write(c.frequency); w.Write(c.frequency * c.channels * 2); w.Write((short)(c.channels * 2)); w.Write((short)16); w.Write(0x61746164); w.Write(n);
                        foreach (var x in d) w.Write((short)(Mathf.Clamp(x, -1, 1) * 32767));
                    }
                    Debug.Log($"[NoraVN] {Path.GetFileName(f)}: {c.length:F1} sn, {c.channels} kanal");
                }
            }
            finally { AssetDatabase.DeleteAsset(gecici); }
            EditorApplication.Exit(0);
        }
    }
}
