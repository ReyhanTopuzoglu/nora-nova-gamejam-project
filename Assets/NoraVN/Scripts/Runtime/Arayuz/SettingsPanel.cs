using System.Collections.Generic;
using NoraDili;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Ses, yazı hızı, tam ekran ve dil ayarları; karakter kartlarına da buradan geçilir. Ana menüde ve oyunda aynı panel kullanılır.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider master, music, effects, textSpeed; [SerializeField] Toggle fullscreen; [SerializeField] Button close;
        [SerializeField, Tooltip("Dil dosyasındaki her dil için bir kopyası çıkar.")] Button languageTemplate; [SerializeField] Button cardsButton; [SerializeField] ProfilePanel cards; [SerializeField] Color selected = Color.white, unselected = Color.gray;
        bool loading, wired; SaveManager Save => GameManager.Instance.Save; readonly Dictionary<string, Button> languages = new Dictionary<string, Button>();
        public Slider MusicSlider => music;
        public Button LanguageButton(string code) => languages.TryGetValue(code, out var b) ? b : null;

        void OnEnable()
        {
            if (!GameManager.Instance) return;
            var s = Save.Settings; loading = true; master.value = s.master; music.value = s.music; effects.value = s.effects; textSpeed.value = s.charsPerSecond; fullscreen.isOn = s.fullscreen; loading = false;
            if (!wired)
            {
                wired = true; foreach (var x in new[] { master, music, effects, textSpeed }) x.onValueChanged.AddListener(_ => Read());
                fullscreen.onValueChanged.AddListener(_ => { if (loading) return; Read(); Screen.fullScreen = Save.Settings.fullscreen; }); close.onClick.AddListener(Close); cardsButton.onClick.AddListener(() => cards.gameObject.SetActive(true));
                languageTemplate.gameObject.SetActive(false); foreach (var k in Dil.Kodlar) { var code = k; var b = Instantiate(languageTemplate, languageTemplate.transform.parent); b.name = "Dil_" + code; b.gameObject.SetActive(true); b.GetComponentInChildren<TMP_Text>().text = Dil.Ad(code); b.onClick.AddListener(() => SetLanguage(code)); languages[code] = b; }
            }
            Mark();
        }
        /// <summary>Dili hemen uygular ve kaydeder.</summary>
        public void SetLanguage(string code) { Dil.Sec(code); Save.Settings.language = Dil.Kod; Save.SaveSettings(); Mark(); }
        void Mark() { foreach (var p in languages) { bool on = p.Key == Dil.Kod; p.Value.GetComponentInChildren<TMP_Text>().color = on ? selected : unselected; p.Value.transform.Find("Cizgi").gameObject.SetActive(on); } }
        void Read()
        {
            if (loading) return; var s = Save.Settings;
            s.master = master.value; s.music = music.value; s.effects = effects.value; s.charsPerSecond = textSpeed.value; s.fullscreen = fullscreen.isOn; Save.PreviewSettings();
        }
        public void Close() { Save.SaveSettings(); gameObject.SetActive(false); }
    }
}
