using System.Collections;
using System.IO;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Yalnızca "Nora.exe -noraDeneme klasör" ile çalışır: kaydı o klasörden okur, kaldığı yerden sürdürür, hazır sahneyi geçer, anı videosunun görüntüsünü alıp kapanır. Normal oyunda hiçbir şey yapmaz.</summary>
    public class BuildSmokeTest : MonoBehaviour
    {
        static string folder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            folder = null; if (Application.isEditor) return; var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-noraDeneme"); if (i < 0 || i + 1 >= a.Length) return;
            folder = a[i + 1]; SaveManager.FolderOverride = folder; var g = new GameObject("BuildSmokeTest"); DontDestroyOnLoad(g); g.AddComponent<BuildSmokeTest>(); Application.runInBackground = true;
        }
        IEnumerator Start()
        {
            MainMenu menu; while (!(menu = FindFirstObjectByType<MainMenu>())) yield return null; yield return new WaitForSecondsRealtime(1); menu.Resume();
            CutscenePlayer p; while (!(p = FindFirstObjectByType<CutscenePlayer>())) yield return null; bool began = false, scene = false, waited = false; float clock = 0; int shots = 0; while (!p.IsVideoPlaying && !(began && !p.IsPlaying)) { began |= p.IsPlaying; if (p.Sequence && p.Sequence.NeedsPlayer) { if (!waited) { waited = true; yield return new WaitForSecondsRealtime(2); ScreenCapture.CaptureScreenshot(Path.Combine(folder, "bekleme.png")); yield return new WaitForSecondsRealtime(.5f); } p.Sequence.ActForPlayer(); } if (began && (clock += Time.unscaledDeltaTime) > 3 + shots * 4 && shots < 8) ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"oyun_{++shots}.png")); if (clock > (System.Environment.CommandLine.Contains("-otomatikTest") ? 400 : 60)) { Debug.Log("[NoraVN.Deneme] 60 sn doldu"); Application.Quit(); } if (p.CanContinue && !scene) { scene = true; ScreenCapture.CaptureScreenshot(Path.Combine(folder, "sahne.png")); yield return new WaitForSecondsRealtime(1); } p.Continue(); yield return null; }
            double last = 0; bool shot = false; while (p.IsVideoPlaying) { last = System.Math.Max(last, p.VideoTime); if (!shot && last > 5) { shot = true; ScreenCapture.CaptureScreenshot(Path.Combine(folder, "video.png")); } yield return null; }
            yield return new WaitForSecondsRealtime(2); ScreenCapture.CaptureScreenshot(Path.Combine(folder, "sonra.png")); yield return new WaitForSecondsRealtime(1); Debug.Log($"[NoraVN.Deneme] video {last:F1} sn oynadi, hata {p.VideoFailed}"); Application.Quit();
        }
    }
}
