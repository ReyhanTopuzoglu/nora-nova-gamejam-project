using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Hikâye verisindeki eksik ve hatalı bağlantıları bulur, yer tutucuların listesini yazar.</summary>
    public static class VNDenetim
    {
        static IEnumerable<T> Hepsi<T>() where T : ScriptableObject => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { VNYol.Veri }).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)));

        [MenuItem("Tools/Nora VN/Hikâyeyi denetle")]
        public static void Denetle()
        {
            var h = Hatalar(); foreach (var x in h) Debug.LogWarning("[NoraVN] " + x); Debug.Log($"[NoraVN] Denetim bitti: {h.Count} sorun. Yer tutucu listesi: {YerTutucular()}");
        }
        public static List<string> Hatalar()
        {
            var h = new List<string>(); var c = AssetDatabase.LoadAssetAtPath<GameConfig>(VNYol.Config); if (!c) { h.Add("GameConfig yok"); return h; }
            var sahneler = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)).ToHashSet(); foreach (var s in new[] { c.menuScene, c.loadingScene, c.gameScene }) if (!sahneler.Contains(s)) h.Add("Build Settings'te yok: " + s);
            foreach (var g in c.stats.GroupBy(s => s ? s.id : "(boş)").Where(g => g.Count() > 1 || g.Key == "(boş)")) h.Add("Özellik listesinde tekrar ya da boşluk: " + g.Key);
            foreach (var b in c.chapters)
            {
                foreach (var n in b.nodes.Where(n => n && n.memoryVideo && (n.memoryVideo.width == 0 || n.memoryVideo.length <= 0))) h.Add($"{n.name}: anı videosu okunamıyor");
                foreach (var g in b.nodes.GroupBy(n => n ? n.id : "(boş)").Where(g => g.Count() > 1 || string.IsNullOrEmpty(g.Key) || g.Key == "(boş)")) h.Add($"{b.name}: düğüm id'si tekrar ya da boş: {g.Key}");
                var ulasilan = new HashSet<StoryNode>(); var sira = new Queue<StoryNode>(); if (b.First) sira.Enqueue(b.First);
                while (sira.Count > 0) { var n = sira.Dequeue(); if (!n || !ulasilan.Add(n)) continue; if (!b.nodes.Contains(n)) h.Add($"{n.name}: bölümün düğüm listesinde yok (kayıt bulamaz)"); sira.Enqueue(n.next); foreach (var s in n.choices) sira.Enqueue(s.next); foreach (var s in n.playedInScene) sira.Enqueue(s); }
                foreach (var n in b.nodes.Where(n => n)) { if (!ulasilan.Contains(n)) h.Add($"{n.name}: hiçbir yoldan ulaşılamıyor"); Dugum(n, sahneler, c, h); }
            }
            return h;
        }
        static void Dugum(StoryNode n, HashSet<string> sahneler, GameConfig c, List<string> h)
        {
            if (!n.background || !n.background.sprite) h.Add($"{n.name}: arka plan yok"); if (!string.IsNullOrEmpty(n.cutsceneScene) && !sahneler.Contains(n.cutsceneScene)) h.Add($"{n.name}: '{n.cutsceneScene}' Build Settings'te yok");
            void Kadro(List<StageChange> l, string yer) { foreach (var s in l) { if (!s.character) h.Add($"{yer}: karakter boş"); else if (!s.hide && s.character.Pose(s.pose) == null) h.Add($"{yer}: {s.character.name} için poz görseli yok"); else if (!string.IsNullOrEmpty(s.pose) && !s.character.HasPose(s.pose)) h.Add($"{yer}: {s.character.name} için '{s.pose}' pozu yok"); } }
            void Puan(List<StatChange> l, string yer) { foreach (var s in l) if (!s.stat) h.Add($"{yer}: özellik boş"); else if (!c.stats.Contains(s.stat)) h.Add($"{yer}: {s.stat.name} GameConfig listesinde yok"); }
            void Cift(List<StageChange> l, BackgroundDefinition b, string yer) { if (b) foreach (var s in l) if (!s.hide && b.paintedCharacters.Contains(s.character)) h.Add($"{yer}: {s.character.name} arka planda zaten çizili, sahnede iki kez görünür"); }
            var bg = n.background; var sahnede = n.cast.Where(s => !s.hide).ToList(); Cift(sahnede, bg, n.name);
            for (int i = 0; i < n.lines.Count; i++) { var l = n.lines[i]; if (l.background) bg = l.background; foreach (var s in l.stage) { sahnede.RemoveAll(x => x.character == s.character); if (!s.hide) sahnede.Add(s); } if (l.background || l.stage.Count > 0) Cift(sahnede, bg, $"{n.name}, satır {i + 1}"); }
            Kadro(n.cast, n.name); Puan(n.rewards, n.name);
            for (int i = 0; i < n.lines.Count; i++) { var l = n.lines[i]; string y = $"{n.name}, satır {i + 1}"; if (string.IsNullOrWhiteSpace(l.text)) h.Add($"{y}: metin boş"); if (l.speaker && !string.IsNullOrEmpty(l.expression) && !l.speaker.HasExpression(l.expression)) h.Add($"{y}: {l.speaker.name} için '{l.expression}' ifadesi yok"); Kadro(l.stage, y); }
            foreach (var s in n.choices) { if (string.IsNullOrWhiteSpace(s.text)) h.Add($"{n.name}: seçenek metni boş"); Puan(s.stats, n.name + " seçeneği"); }
            if (n.minigame) { if (!n.minigame.prefab) h.Add($"{n.minigame.name}: prefab bağlı değil"); if (!n.minigame.settings) h.Add($"{n.minigame.name}: ayar dosyası bağlı değil"); Puan(n.minigame.rewards, n.minigame.name); }
        }
        public static string YerTutucular()
        {
            var b = new StringBuilder("# Yer tutucular\n\nBu liste Tools > Nora VN > Hikâyeyi denetle ile yenilenir.\n\n## Görseller\n\n");
            foreach (var x in Hepsi<CharacterDefinition>().Where(x => x.placeholder)) b.AppendLine($"- Karakter: {x.displayName} (`{AssetDatabase.GetAssetPath(x)}`)"); foreach (var x in Hepsi<CharacterDefinition>().Where(x => x.displayName.Contains("yer tutucu"))) b.AppendLine($"- Karakter adı: {x.id} (`{AssetDatabase.GetAssetPath(x)}`)"); foreach (var x in Hepsi<BackgroundDefinition>().Where(x => x.placeholder)) b.AppendLine($"- Arka plan: {x.title} (`{AssetDatabase.GetAssetPath(x)}`)"); foreach (var x in Hepsi<MemoryPuzzleSettings>().Where(x => x.placeholderImage)) b.AppendLine($"- Anı puzzle görseli (`{AssetDatabase.GetAssetPath(x)}`)");
            b.AppendLine("\n## Geçici metin içeren düğümler\n"); foreach (var n in Hepsi<StoryNode>().OrderBy(n => n.id)) { int k = n.lines.Count(l => l.text.Contains("[Yer tutucu]")) + n.choices.Count(s => s.text.Contains("[Yer tutucu]")); if (k > 0) b.AppendLine($"- {n.title}: {k} metin (`{AssetDatabase.GetAssetPath(n)}`)"); }
            b.AppendLine("\n## Geçici mini oyun içeriği\n"); foreach (var m in Hepsi<MinigameDefinition>().Where(m => m.placeholder)) b.AppendLine($"- {m.title} (`{AssetDatabase.GetAssetPath(m)}`)");
            string yol = VNYol.Kok + "/YER_TUTUCULAR.md"; File.WriteAllText(yol, b.ToString()); AssetDatabase.ImportAsset(yol); return yol;
        }
    }
}
