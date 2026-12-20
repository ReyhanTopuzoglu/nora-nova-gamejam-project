using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Oyunun tek giriş noktası: bölümler, özellikler, karakterler ve sahne adları.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Oyun Ayarları", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public List<StoryChapter> chapters = new List<StoryChapter>();
        public List<StatDefinition> stats = new List<StatDefinition>();
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();
        public string menuScene = "VN_AnaMenu", loadingScene = "VN_Yukleme", gameScene = "VN_Oyun";
        public StoryChapter FindChapter(string id) { var c = chapters.Find(x => x && x.id == id); return c ? c : chapters.Count > 0 ? chapters[0] : null; }
    }
}
