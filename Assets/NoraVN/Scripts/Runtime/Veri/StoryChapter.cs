using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [CreateAssetMenu(menuName = "Nora VN/Bölüm", fileName = "Bolum")]
    public class StoryChapter : ScriptableObject
    {
        public string id; public string title;
        [Tooltip("Bölümdeki bütün düğümler. İlk sıradaki düğüm başlangıçtır.")] public List<StoryNode> nodes = new List<StoryNode>();
        public StoryNode First => nodes.Count > 0 ? nodes[0] : null;
        public StoryNode Find(string nodeId) => nodes.Find(n => n && n.id == nodeId);
    }
}
