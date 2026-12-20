using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoraVN
{
    /// <summary>
    /// Oyunun genel akışı: yeni oyun, devam, ana menü, çıkış. Sahneler arasında yaşar.
    /// Yalnızca VN sahnelerindeki "VN_Sistemler" prefab'ından doğar; projenin diğer sahnelerini etkilemez.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        /// <summary>Yükleme ekranının açacağı sahne.</summary>
        public static string PendingScene { get; private set; }

        [SerializeField] GameConfig config;
        public GameConfig Config => config;
        public SaveManager Save { get; private set; }
        public PlayerStatsManager Stats { get; private set; }
        public AudioManager Audio { get; private set; }

        void Awake()
        {
            if (Instance && Instance != this) { gameObject.SetActive(false); Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            Save = GetComponent<SaveManager>(); Stats = GetComponent<PlayerStatsManager>(); Audio = GetComponent<AudioManager>();
            Stats.ResetAll(config);
        }

        public void NewGame() { BeginNew(); LoadWithScreen(config.gameScene); }
        public bool Continue() { if (!Resume()) return false; LoadWithScreen(config.gameScene); return true; }
        /// <summary>Oyun sahnesi editörde doğrudan açıldığında da çalışsın diye: kayıt varsa devam, yoksa yeni oyun.</summary>
        public void EnsureSession() { if (Save.Current == null && !Resume()) BeginNew(); }

        void BeginNew()
        {
            var ch = config.chapters[0]; Stats.ResetAll(config);
            Save.Current = new SaveData { chapterId = ch.id, nodeId = ch.First.id };
        }
        bool Resume() { if (!Save.LoadProgress()) return false; Stats.CopyFrom(Save.Current, config); return true; }

        public void SaveGame() { if (Save.Current == null) return; Stats.CopyTo(Save.Current); Save.SaveProgress(); }
        public void ToMainMenu()
        {
            SaveGame(); Save.Current = null; Audio.SetMuted(false); Audio.PlayMusic(null); Audio.PlayAmbience(null); SceneManager.LoadScene(config.menuScene);
        }
        public void QuitGame()
        {
            SaveGame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void LoadWithScreen(string scene) { PendingScene = scene; SceneManager.LoadScene(config.loadingScene); }
    }
}
