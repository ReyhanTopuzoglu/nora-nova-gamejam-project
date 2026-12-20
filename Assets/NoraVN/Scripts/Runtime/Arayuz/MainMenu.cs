using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] Button start, resume, settings, quit; [SerializeField] SettingsPanel settingsPanel; [SerializeField] ConfirmDialog confirm;
        public bool CanResume => resume.interactable;
        void Start()
        {
            bool has = GameManager.Instance.Save.HasSave; resume.interactable = has; resume.GetComponentInChildren<TMP_Text>().alpha = has ? 1 : .4f;
            start.onClick.AddListener(StartGame); resume.onClick.AddListener(Resume); settings.onClick.AddListener(() => settingsPanel.gameObject.SetActive(true));
            quit.onClick.AddListener(() => confirm.Ask("Oyundan çıkmak istiyor musun?", "Çık", GameManager.Instance.QuitGame));
        }
        public void StartGame()
        {
            if (GameManager.Instance.Save.HasSave) confirm.Ask("Yeni oyun başlarsa kayıtlı ilerlemen silinir. Başlansın mı?", "Başla", GameManager.Instance.NewGame);
            else GameManager.Instance.NewGame();
        }
        public void Resume() => GameManager.Instance.Continue();
    }
}
