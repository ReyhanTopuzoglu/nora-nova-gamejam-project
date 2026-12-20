using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace NoraHospitalBird.EditorTools
{
    /// <summary>Önizleme: test karelerini (frames.bin) ve ses miksajını (wav) tek bir sesli MP4'te birleştirir. Ek paket gerekmez.</summary>
    public static class HospitalBirdPreviewEncoder
    {
        public static void EncodeCommandLine()
        {
            int code = 0;
            try
            {
                string dir = HospitalBirdSceneBuilder.Arg("-hbOut", Path.GetFullPath("../Nora-bird-preview-cikti"));
                string wav = HospitalBirdSceneBuilder.Arg("-hbWav", Path.Combine(dir, "HastanePenceresi_Kus_ses.wav"));
                string mp4 = HospitalBirdSceneBuilder.Arg("-hbMp4", Path.Combine(dir, "HastanePenceresi_Kus_sesli.mp4"));
                var br = new BinaryReader(File.OpenRead(Path.Combine(dir, "frames.bin")));
                int fps = br.ReadInt32();
                // wav (16 bit stereo 48 kHz)
                var wb = File.ReadAllBytes(wav);
                int dataAt = 12; int dataLen = 0;
                while (dataAt < wb.Length - 8)
                {
                    string id = System.Text.Encoding.ASCII.GetString(wb, dataAt, 4); int len = BitConverter.ToInt32(wb, dataAt + 4);
                    if (id == "data") { dataAt += 8; dataLen = len; break; }
                    dataAt += 8 + len;
                }
                int totalSamples = dataLen / 4;
                var v = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = 1280, height = 720, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                var a = new AudioTrackAttributes { sampleRate = new MediaRational(48000), channelCount = 2, language = "tr" };
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var frameTex = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
                int spf = 48000 / fps; int pos = 0, frames = 0;
                using (var enc = new MediaEncoder(mp4, v, a))
                using (var buf = new NativeArray<float>(spf * 2, Allocator.Persistent))
                {
                    var tmp = new float[spf * 2];
                    while (br.BaseStream.Position < br.BaseStream.Length)
                    {
                        int len = br.ReadInt32(); var jpg = br.ReadBytes(len);
                        tex.LoadImage(jpg);
                        frameTex.SetPixels32(tex.GetPixels32()); frameTex.Apply();
                        enc.AddFrame(frameTex);
                        for (int i = 0; i < spf * 2; i++)
                        {
                            int s = pos * 2 + i;
                            tmp[i] = s < totalSamples * 2 ? BitConverter.ToInt16(wb, dataAt + s * 2) / 32768f : 0f;
                        }
                        buf.CopyFrom(tmp); enc.AddSamples(buf);
                        pos += spf; frames++;
                    }
                }
                br.Close();
                Debug.Log($"[HospitalBird] Sesli önizleme: {mp4} ({frames} kare)");
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
