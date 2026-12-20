using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Oyundaki bütün görünen metinleri toplar (veri dosyaları, sahneler, prefab'lar). Merkezî dil dosyasında karşılığı olmayanları listeler.</summary>
    public static class VNDil
    {
        static readonly HashSet<string> Alanlar = new HashSet<string> { "text", "title", "displayName", "description", "instructions", "name", "message", "choicePrompt", "memoryCaption", "goalMessage", "startMessage", "hintMessage", "openMessage", "solvedMessage", "wrongMessage", "rightMessage", "extraHint", "wrongText", "cardTitle", "cardText", "quote",
            "metin", "mesaj", "kilitliMesaji", "ilkMesaj", "bitisMesaji", "yanlisMetni", "dogruMetni", "baslaMetni", "izleMetni", "oynaMetni", "sozler", "m_text", "m_Text", "hiddenText" };

        static void Gez(Object o, string yer, List<(string metin, string yer)> l)
        {
            var so = new SerializedObject(o); var p = so.GetIterator();
            while (p.Next(true)) if (p.propertyType == SerializedPropertyType.String)
            {
                string ad = p.propertyPath.Contains("Array.data") && (p.name == "data") ? p.propertyPath.Split('.').Reverse().Skip(2).FirstOrDefault() : p.name;
                if ((Alanlar.Contains(ad) || ad == "traits") && !string.IsNullOrWhiteSpace(p.stringValue)) l.Add((p.stringValue, yer + "|" + ad));
            }
        }
        /// <summary>Bütün metinler, oyundaki sırasıyla: hikâye, öteki veriler, sahneler, prefab'lar.</summary>
        public static List<(string metin, string yer)> Topla()
        {
            var l = new List<(string, string)>(); var config = AssetDatabase.LoadAssetAtPath<GameConfig>(VNYol.Config);
            foreach (var b in config.chapters) foreach (var n in b.nodes) Gez(n, "dugum/" + n.name, l);
            foreach (var g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { VNYol.Veri })) { var o = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g)); if (!o || o.name == "Sincap" || o.name == "Ayar_SincapYolu" || o.name == "SincabinEvi" || o.name == "Ayar_Tablo" || o is StoryNode || o is BackgroundDefinition || o is StoryChapter) continue; Gez(o, "veri/" + o.name, l); }
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { VNYol.Prefab })) { var o = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)); foreach (var c in o.GetComponentsInChildren<MonoBehaviour>(true)) if (c) Gez(c, "prefab/" + o.name + "/" + c.name, l); }
            foreach (var s in EditorBuildSettings.scenes.Where(s => s.enabled))
            {
                var sahne = EditorSceneManager.OpenScene(s.path); foreach (var k in sahne.GetRootGameObjects()) foreach (var c in k.GetComponentsInChildren<MonoBehaviour>(true)) if (c) Gez(c, "sahne/" + sahne.name + "/" + c.name, l);
            }
            return l;
        }
        /// <summary>Kart metinlerini yazar, panelleri kurar, dil dosyasındaki eksikleri listeler. Tekrar çalıştırılabilir.</summary>
        public static void RunKur()
        {
            void Kart(string ad, int sira, string unvan, string metin, string soz) { var c = AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{VNYol.Veri}/Karakterler/{ad}.asset"); if (!c) throw new System.Exception("Karakter yok: " + ad); c.cardOrder = sira; c.cardTitle = unvan; c.cardText = metin; c.quote = soz; if (ad == "Kus") c.displayName = "Mektupçu Kuş"; EditorUtility.SetDirty(c); }
            // Büşra'nın 2026-12-20'de onayladığı metinler
            Kart("Nora", 1, "Meraklı yolcu", "Nar ağaçlarının arasındaki küçük bir köyde yaşar. 08.59'da durmuş eski bir saat, onu hiç tanımadığı bir dünyaya taşır.", "\"Bu ev sanki susarak çağırıyor beni. Bir bakıp çıkacağım.\"");
            Kart("Nova", 2, "Nora'nın ikizi", "Nora'nın ikiz kardeşi. Birlikte paylaştıkları bir nar, Nora'nın anılarında sıcacık durur.", "\"Çeşmeler çok anlamlı ve sembolik şeyler, değil mi Nora?\"");
            Kart("Tavsan", 3, "Yolunu arayan tavşan", "Boynunda yıpranmış bir atkı, elinde solmuş bir çiçek var. Evinden çok uzaklaştı ve geri dönemiyor.", "\"İyiyim demek isterdim...\"");
            Kart("Isimsiz", 4, "Fanuslar Ülkesi'nin rehberi", "Unutulan anıların düştüğü ülkede yaşar. Bu dünyanın kurallarını bilir.", "\"Zaman hiçbir karşılık olmadan verilmez.\"");
            Kart("KopruBekcisi", 5, "Kairos Köprüsü'nün cini", "Kırık köprüde yaşar. Bu dünyaya ait olmayanı hemen fark eder.", "\"Dikkatli ol. Herkese güvenme.\"");
            Kart("Kus", 6, "Sessiz haberci", "Nora'ya mektup getirir. Mektubun nereden geldiği bilinmez.", "\"Bazı mektuplar sahibini kendi bulur.\"");
            Kart("Anne", 7, "Yuvanın sesi", "Nora ile Nova'nın annesi. En zor anda Nora'nın yanındadır.", "\"Buradayım canım.\"");
            Kart("Baba", 8, "Sakin liman", "Nora ile Nova'nın babası. Sakin, anlayışlı ve çocuklarına düşkündür.", "\"Güven, bazen sessizce yanında durmaktır.\"");
            AssetDatabase.SaveAssets(); VNSahneKurucu.KartVeDilKur(); Eksik(); EditorApplication.Exit(0);
        }
        /// <summary>Dil dosyasında satırı olmayan metinler: Logs/dil_eksik.tsv</summary>
        public static int Eksik()
        {
            var e = Topla().Where(x => x.metin.Any(char.IsLetter) && !Sayilmaz(x) && !NoraDili.Dil.Var(x.metin.StartsWith("Nora: ") ? x.metin.Substring(6) : x.metin)).GroupBy(x => x.metin).ToList(); File.WriteAllLines("Logs/dil_eksik.tsv", e.Select(g => g.First().yer + "\t" + g.Key.Replace("\n", "\\n"))); Debug.Log($"[NoraVN] dil dosyasında eksik: {e.Count}"); return e.Count;
        }
        // oyuncunun görmediği alanlar: sahne içi ses/durak adları, kartlara geçince gösterilmeyen eski profil yazıları, şablonlar
        static bool Sayilmaz((string metin, string yer) x) => x.yer.StartsWith("sahne/IkinciEvrenTanitim") || (x.yer.StartsWith("veri/") && x.yer.EndsWith("|traits")) || (x.yer.StartsWith("veri/") && x.yer.EndsWith("|description") && !x.metin.StartsWith("Yer tutucu")) || x.yer.EndsWith("/Tus|m_Text");
        public static void RunEksik() { Eksik(); EditorApplication.Exit(0); }
        public static void RunTopla()
        {
            var b = new System.Text.StringBuilder(); foreach (var g in Topla().GroupBy(x => x.metin)) b.AppendLine(g.First().yer + "\t" + g.Key.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n"));
            File.WriteAllText("Logs/metinler.tsv", b.ToString()); Debug.Log("[NoraVN] metinler toplandı"); EditorApplication.Exit(0);
        }
    }
}
