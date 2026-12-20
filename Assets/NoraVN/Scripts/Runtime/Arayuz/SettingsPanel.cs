using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Ses, yazı hızı ve tam ekran ayarları. Ana menüde ve oyunda aynı panel kullanılır.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider master, music, effects, textSpeed; [SerializeField] Toggle fullscreen; [SerializeField] Button close;
        bool loading, wired; SaveManager Save => GameManager.Instance.Save;
        public Slider MusicSlider => music;

        void OnEnable()
        {
            if (!GameManager.Instance) return;
            var s = Save.Settings; loading = true; master.value = s.master; music.value = s.music; effects.value = s.effects; textSpeed.value = s.charsPerSecond; fullscreen.isOn = s.fullscreen; loading = false;
            if (wired) return; wired = true;
            foreach (var x in new[] { master, music, effects, textSpeed }) x.onValueChanged.AddListener(_ => Read());
            fullscreen.onValueChanged.AddListener(_ => { if (loading) return; Read(); Screen.fullScreen = Save.Settings.fullscreen; }); close.onClick.AddListener(Close);
        }
        void Read()
        {
            if (loading) return; var s = Save.Settings;
            s.master = master.value; s.music = music.value; s.effects = effects.value; s.charsPerSecond = textSpeed.value; s.fullscreen = fullscreen.isOn; Save.PreviewSettings();
        }
        public void Close() { Save.SaveSettings(); gameObject.SetActive(false); }
    }
}
