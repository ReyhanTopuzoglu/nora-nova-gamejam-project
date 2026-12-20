using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace NoraVN
{
    /// <summary>Projede hazır duran bir Unity sahnesini (çeşme, ağaç, hastane...) hikâyenin içinde oynatır, sonra geri döner. Sahne dosyası değişmez.</summary>
    public class CutscenePlayer : MonoBehaviour
    {
        [SerializeField] Canvas gameCanvas; [SerializeField] GameObject gameCamera; [SerializeField] ScreenFader fader; [SerializeField] Button continueButton; [SerializeField] GameObject videoLayer; [SerializeField] RawImage videoImage; [SerializeField] VideoPlayer video; [SerializeField] AudioSource videoSound;
        /// <summary>Kendi bitişini bildirmeyen hazır sahneler için dışarıdan bağlanan köprü.</summary>
        public static System.Func<Scene, CutsceneSequence> FindSequence;
        public CutsceneSequence Sequence { get; private set; }
        bool skip; public bool IsPlaying { get; private set; }
        /// <summary>Anı videosu ekranda oynuyor.</summary>
        public bool IsVideoPlaying { get; private set; }
        public double VideoTime => video.time;
        public bool VideoFailed { get; private set; }
        public bool CanContinue => continueButton.gameObject.activeSelf;

        void Awake() { continueButton.onClick.AddListener(Continue); continueButton.gameObject.SetActive(false); videoLayer.SetActive(false); video.errorReceived += (v, m) => { VideoFailed = true; Debug.LogWarning("[NoraVN] Video oynatılamadı: " + m); }; }
        public void Continue() { if (CanContinue) skip = true; }

        public IEnumerator Play(string sceneName, float minSeconds, VideoClip clip = null, bool stayDark = false)
        {
            bool hasScene = !string.IsNullOrEmpty(sceneName); if (hasScene && !Application.CanStreamedLevelBeLoaded(sceneName)) { Debug.LogWarning($"[NoraVN] '{sceneName}' Build Settings'te yok, atlandı."); hasScene = false; }
            if (!hasScene && !clip) { yield return fader.To(0); yield break; }
            IsPlaying = true; skip = false; yield return fader.To(1);
            GameManager.Instance.Audio.SetMuted(true); gameCanvas.enabled = false; gameCamera.SetActive(false);
            if (hasScene) yield return PlayScene(sceneName, minSeconds);
            gameCamera.SetActive(true); if (clip) yield return PlayVideo(clip);
            gameCanvas.enabled = true; GameManager.Instance.Audio.SetMuted(false); IsPlaying = false;
            if (!stayDark) yield return fader.To(0);
        }

        IEnumerator PlayScene(string sceneName, float minSeconds)
        {
            var home = SceneManager.GetActiveScene(); yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName(sceneName); SceneManager.SetActiveScene(scene);
            yield return null; CutsceneSequence sequence = null; foreach (var g in scene.GetRootGameObjects()) if (!sequence) sequence = g.GetComponentInChildren<CutsceneSequence>();
            if (!sequence && FindSequence != null) sequence = FindSequence(scene); Sequence = sequence;
            yield return fader.To(0);
            if (sequence) { sequence.Begin(); while (!sequence.Finished) yield return null; }
            else for (float t = 0; t < minSeconds; t += Time.unscaledDeltaTime) yield return null;
            if (!sequence || sequence.WaitForPlayer) { continueButton.gameObject.SetActive(true); while (!skip) yield return null; }
            continueButton.gameObject.SetActive(false); yield return fader.To(1);
            SceneManager.SetActiveScene(home); yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Hazır sahnenin içinden anı videosu oynatır, sonra aynı sahneye döner (Dilek Ağacı'ndaki kurdeleler).</summary>
        public IEnumerator PlayMemory(VideoClip clip) { yield return fader.To(1); yield return PlayVideo(clip); yield return fader.To(0); }

        /// <summary>Videoyu karartmadan açar, sonuna kadar oynatır, karartarak kapatır. Açılamazsa hikâye takılmadan sürer.</summary>
        IEnumerator PlayVideo(VideoClip clip)
        {
            var rt = new RenderTexture((int)clip.width, (int)clip.height, 0); VideoFailed = false; bool ended = false; void End(VideoPlayer v) => ended = true; video.loopPointReached += End;
            videoLayer.SetActive(true); videoImage.texture = rt; videoImage.GetComponent<AspectRatioFitter>().aspectRatio = (float)clip.width / clip.height;
            video.clip = clip; video.targetTexture = rt; videoSound.volume = GameManager.Instance.Save.Settings.effects; video.SetTargetAudioSource(0, videoSound); video.Prepare();
            for (float t = 0; !video.isPrepared && !VideoFailed && t < 10; t += Time.unscaledDeltaTime) yield return null;
            if (video.isPrepared && !VideoFailed)
            {
                video.Play(); while (video.frame < 1 && !ended && !VideoFailed) yield return null;
                IsVideoPlaying = true; yield return fader.To(0); float left = (float)clip.length + 5; while (!ended && !VideoFailed && left > 0) { left -= Time.unscaledDeltaTime; yield return null; }
                yield return fader.To(1); IsVideoPlaying = false;
            }
            else Debug.LogWarning($"[NoraVN] '{clip.name}' videosu açılamadı, atlandı.");
            video.loopPointReached -= End; video.Stop(); video.targetTexture = null; videoImage.texture = null; videoLayer.SetActive(false); rt.Release(); Destroy(rt);
        }
    }
}
