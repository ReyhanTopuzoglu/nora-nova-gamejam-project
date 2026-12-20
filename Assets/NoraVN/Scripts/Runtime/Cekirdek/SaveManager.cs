using System;
using System.IO;
using UnityEngine;

namespace NoraVN
{
    /// <summary>İlerlemeyi ve ayarları ayrı JSON dosyalarında saklar. Ayarlar yeni oyunda silinmez.</summary>
    public class SaveManager : MonoBehaviour
    {
        /// <summary>Testler gerçek kayda dokunmasın diye klasör değiştirilebilir.</summary>
        public static string FolderOverride;
        public static string Folder => string.IsNullOrEmpty(FolderOverride) ? Path.Combine(Application.persistentDataPath, "NoraVN") : FolderOverride;
        static string SavePath => Path.Combine(Folder, "kayit.json");
        static string SettingsPath => Path.Combine(Folder, "ayarlar.json");

        public SaveData Current { get; set; }
        public SettingsData Settings { get; private set; } = new SettingsData();
        public event Action SettingsChanged;

        void Awake() { Settings = Read<SettingsData>(SettingsPath) ?? new SettingsData(); NoraDili.Dil.Sec(Settings.language); }

        public bool HasSave => Read<SaveData>(SavePath) is SaveData s && !string.IsNullOrEmpty(s.nodeId);
        public bool LoadProgress() { var s = Read<SaveData>(SavePath); if (s == null || string.IsNullOrEmpty(s.nodeId)) return false; Current = s; return true; }
        public void SaveProgress()
        {
            if (Current == null) return;
            Current.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); Write(SavePath, Current);
        }
        public void SaveSettings() { Write(SettingsPath, Settings); SettingsChanged?.Invoke(); }
        /// <summary>Kaydırıcı oynarken dosyaya yazmadan değişikliği duyurur.</summary>
        public void PreviewSettings() => SettingsChanged?.Invoke();

        static T Read<T>(string path) where T : class
        {
            try { return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning($"[NoraVN] Kayıt okunamadı ({path}): {e.Message}"); return null; }
        }
        static void Write(string path, object data)
        {
            try
            {
                Directory.CreateDirectory(Folder); string tmp = path + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);   // yarım kalan yazma eski kaydı bozmasın
            }
            catch (Exception e) { Debug.LogError($"[NoraVN] Kayıt yazılamadı ({path}): {e.Message}"); }
        }
    }
}
