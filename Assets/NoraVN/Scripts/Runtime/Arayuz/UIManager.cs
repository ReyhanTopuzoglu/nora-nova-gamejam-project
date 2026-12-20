using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Üst menü, paneller, büyüteç modu ve puan bildirimi. Herhangi bir panel açıkken hikâye durur.</summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] DialogueManager dialogue; [SerializeField] BackgroundManager backgrounds; [SerializeField] StoryManager story;
        [Header("Üst menü")] [SerializeField] Button menuButton; [SerializeField] Button menuCatcher; [SerializeField] GameObject menuList;
        [SerializeField] Button profileButton, statsButton, settingsButton, mainMenuButton, quitButton;
        [Header("Paneller")] [SerializeField] GameObject profilePanel; [SerializeField] GameObject statsPanel; [SerializeField] Button profileClose, statsClose;
        [SerializeField] SettingsPanel settingsPanel; [SerializeField] ConfirmDialog confirm;
        [Header("Büyüteç")] [SerializeField] Button inspectButton; [SerializeField] Button inspectBack; [SerializeField] GameObject inspectRoot; [SerializeField] CanvasGroup[] hiddenWhileInspecting; [SerializeField, Tooltip("Bu olayda incelenecek nesne varsa büyüteçte görünen işaret.")] GameObject inspectBadge;
        [Header("Diğer")] [SerializeField] TMP_Text nodeTitle; [SerializeField] TMP_Text toast; [SerializeField] CanvasGroup toastGroup; [SerializeField] GameObject endPanel; [SerializeField] Button endMenuButton;

        public bool Inspecting { get; private set; }
        public bool Blocked => Inspecting || menuList.activeSelf || profilePanel.activeSelf || statsPanel.activeSelf || settingsPanel.gameObject.activeSelf || confirm.IsOpen || endPanel.activeSelf;
        GameManager game; CutscenePlayer cutscenes; Coroutine toastRoutine;

        void Awake()
        {
            game = GameManager.Instance; cutscenes = FindFirstObjectByType<CutscenePlayer>();
            menuButton.onClick.AddListener(ToggleMenu); menuCatcher.onClick.AddListener(ToggleMenu);
            profileButton.onClick.AddListener(() => Open(profilePanel)); statsButton.onClick.AddListener(() => Open(statsPanel)); settingsButton.onClick.AddListener(() => Open(settingsPanel.gameObject));
            mainMenuButton.onClick.AddListener(() => { CloseMenu(); confirm.Ask("Ana menüye dönülsün mü? İlerlemen kaydedilecek.", "Ana menü", game.ToMainMenu); });
            quitButton.onClick.AddListener(() => { CloseMenu(); confirm.Ask("Oyundan çıkmak istiyor musun? İlerlemen kaydedilecek.", "Çık", game.QuitGame); });
            inspectButton.onClick.AddListener(() => SetInspect(true)); inspectBack.onClick.AddListener(() => SetInspect(false));
            profileClose.onClick.AddListener(() => profilePanel.SetActive(false)); statsClose.onClick.AddListener(() => statsPanel.SetActive(false));
            endMenuButton.onClick.AddListener(game.ToMainMenu);
            story.NodeStarted += n => { nodeTitle.text = n.title; if (inspectBadge) inspectBadge.SetActive(n.inspectSpots.Count > 0); }; story.ChapterFinished += () => endPanel.SetActive(true); game.Stats.Changed += OnStat;
        }
        void OnDestroy() { if (game && game.Stats) game.Stats.Changed -= OnStat; }
        void Update()
        {
            dialogue.Paused = Blocked; var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame && !(cutscenes && cutscenes.IsPlaying)) Back();   // hazır sahnenin (labirent) Esc'i arkadaki menüyü açmasın
        }
        public void ToggleMenu() { bool on = !menuList.activeSelf; menuList.SetActive(on); menuCatcher.gameObject.SetActive(on); dialogue.Paused = Blocked; }
        void CloseMenu() { menuList.SetActive(false); menuCatcher.gameObject.SetActive(false); }
        void Open(GameObject panel) { CloseMenu(); panel.SetActive(true); }
        void Back()
        {
            if (Inspecting) SetInspect(false); else if (confirm.IsOpen) confirm.Close(); else if (settingsPanel.gameObject.activeSelf) settingsPanel.Close();
            else if (profilePanel.activeSelf) profilePanel.SetActive(false); else if (statsPanel.activeSelf) statsPanel.SetActive(false); else if (!endPanel.activeSelf) ToggleMenu();
        }
        public void SetInspect(bool on)
        {
            Inspecting = on; inspectRoot.SetActive(on); backgrounds.ResetView(); dialogue.Paused = Blocked;
            foreach (var g in hiddenWhileInspecting) { g.alpha = on ? 0 : 1; g.interactable = g.blocksRaycasts = !on; }
        }
        void OnStat(StatDefinition s, int d)
        {
            string line = $"{s.displayName}  {(d > 0 ? "+" : "-")}{Mathf.Abs(d)}";
            if (toastRoutine != null) { StopCoroutine(toastRoutine); toast.text += "\n" + line; } else toast.text = line;
            toastRoutine = StartCoroutine(Toast());
        }
        IEnumerator Toast()
        {
            toastGroup.alpha = 1; yield return new WaitForSecondsRealtime(2.2f);
            while (toastGroup.alpha > 0) { toastGroup.alpha -= Time.unscaledDeltaTime * 2; yield return null; }
            toastRoutine = null;
        }
    }
}
