using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace NovaCesme.EditorTools
{
    /// <summary>
    /// Play Mode testinin karelerini (frames.bin) MP4 videoya çevirir; -novaWav verilirse (16 bit stereo wav)
    /// ses de eklenir. Ek paket gerekmez.
    /// </summary>
    public static class NovaPreviewEncoder
    {
        public static void EncodeCommandLine()
        {
            int code = 0;
            try
            {
                string dir = NovaSceneBuilder.Arg("-novaOut", Path.GetFullPath("../Nova-cesme-preview-cikti"));
                string mp4 = NovaSceneBuilder.Arg("-novaMp4", Path.Combine(dir, "NovaCesmesi_PlayMode.mp4"));
                string frames = NovaSceneBuilder.Arg("-novaFrames", Path.Combine(dir, "frames.bin"));
                string wav = NovaSceneBuilder.Arg("-novaWav", "");
                byte[] wb = null; int dataAt = 0, dataLen = 0, sr = 48000;
                if (wav != "")
                {
                    wb = File.ReadAllBytes(wav);
                    sr = BitConverter.ToInt32(wb, 24);
                    dataAt = 12;
                    while (dataAt < wb.Length - 8)
                    {
                        string id = System.Text.Encoding.ASCII.GetString(wb, dataAt, 4); int len = BitConverter.ToInt32(wb, dataAt + 4);
                        if (id == "data") { dataAt += 8; dataLen = len; break; }
                        dataAt += 8 + len;
                    }
                }
                int totalSamples = dataLen / 4;
                using (var br = new BinaryReader(File.OpenRead(frames)))
                {
                    int fps = br.ReadInt32();
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    Texture2D frame = null; MediaEncoder enc = null; int n = 0, pos = 0;
                    int spf = sr / fps;
                    var tmp = new float[spf * 2];
                    var buf = new NativeArray<float>(spf * 2, Allocator.Persistent);
                    try
                    {
                        while (br.BaseStream.Position < br.BaseStream.Length)
                        {
                            int len = br.ReadInt32(); tex.LoadImage(br.ReadBytes(len));
                            if (enc == null)
                            {
                                var v = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = (uint)tex.width, height = (uint)tex.height, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                                if (wb != null)
                                {
                                    var a = new AudioTrackAttributes { sampleRate = new MediaRational(sr), channelCount = 2, language = "tr" };
                                    enc = new MediaEncoder(mp4, v, a);
                                }
                                else enc = new MediaEncoder(mp4, v);
                                frame = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                            }
                            frame.SetPixels32(tex.GetPixels32()); frame.Apply();
                            enc.AddFrame(frame); n++;
                            if (wb != null)
                            {
                                for (int i = 0; i < spf * 2; i++)
                                {
                                    int s = pos * 2 + i;
                                    tmp[i] = s < totalSamples * 2 ? BitConverter.ToInt16(wb, dataAt + s * 2) / 32768f : 0f;
                                }
                                buf.CopyFrom(tmp); enc.AddSamples(buf); pos += spf;
                            }
                        }
                    }
                    finally { enc?.Dispose(); buf.Dispose(); }
                    Debug.Log($"[NovaCesme] Video: {mp4} ({n} kare, ses: {(wb != null ? "var" : "yok")})");
                }
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
