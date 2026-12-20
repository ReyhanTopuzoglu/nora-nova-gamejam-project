using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Büşra'nın 2026-12-20 istekleri: yarım mektup ikinci kez gelince ekranda harf harf tamamlanır; köprüden geçmeden hemen önce Köprü Cini görünür ve gülümser.
    /// Cümleler değişmez, yalnızca yerleri taşınır. Yeniden çalıştırmak güvenli.
    /// </summary>
    public static class VNMektupCin
    {
        static T V<T>(string yol) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>($"{VNYol.Veri}/{yol}.asset"); if (!a) throw new Exception("Bulunamadı: " + yol); return a; }
        static StoryNode Yeni(string id, StoryNode once)
        {
            string yol = $"{VNYol.Veri}/Hikaye/{id}.asset"; var n = AssetDatabase.LoadAssetAtPath<StoryNode>(yol); if (!n) { n = ScriptableObject.CreateInstance<StoryNode>(); n.id = id; AssetDatabase.CreateAsset(n, yol); }
            var b = V<StoryChapter>("Bolum01"); if (!b.nodes.Contains(n)) { b.nodes.Insert(b.nodes.IndexOf(once) + 1, n); EditorUtility.SetDirty(b); } EditorUtility.SetDirty(n); return n;
        }
        public static void Uygula()
        {
            AssetDatabase.Refresh(); var fanus = V<BackgroundDefinition>("ArkaPlanlar/FanuslarUlkesi");
            // --- mektup
            var kus = V<StoryNode>("Hikaye/12_MektubunKalani"); var sahne = Yeni("12b_MektupTamamlaniyor", kus); var metin = Yeni("12c_MektupMetni", sahne);
            if (kus.lines.Count == 5) { metin.lines = kus.lines.GetRange(3, 2); kus.lines.RemoveRange(3, 2); sahne.next = kus.next; kus.next = sahne; }
            kus.background = fanus; sahne.background = fanus; metin.background = fanus; sahne.title = metin.title = kus.title; sahne.cutsceneScene = "LetterIntroduction"; sahne.cutsceneMinSeconds = 0; sahne.playedInScene = new List<StoryNode> { metin };
            sahne.authorNote = "İlk mektup açık ve yarım hâliyle gelir, silinen kısım sesiyle harf harf yazılır. Cümleler 12c_MektupMetni düğümünde."; metin.authorNote = "Mektubun tamamlanan kısmı. 12b sahnesinin içinde yazılır, ayrıca oynanmaz."; metin.next = sahne.next; EditorUtility.SetDirty(kus);
            // --- Köprü Cini: görünür, taşlar yerinde durunca gülümser, Nora karşıya geçerken kaybolur
            var cin = V<CharacterDefinition>("Karakterler/KopruBekcisi"); const string g = "Assets/NoraVN/Art/Characters/CH_KopruBekcisi_Gulumser.png"; var sp = AssetDatabase.LoadAssetAtPath<Sprite>(g); if (!sp) throw new Exception("Görsel yok: " + g);
            if (!cin.HasPose("Gulumser")) cin.poses.Add(new CharacterPose { id = "Gulumser", sprite = sp, scale = 1 }); EditorUtility.SetDirty(cin);
            var kopru = V<StoryNode>("Hikaye/14_KopruyeDonus"); if (kopru.lines.Count != 3) throw new Exception("Köprü satırları beklenenden farklı"); StageChange S(string poz, bool gizle = false) => new StageChange { character = cin, pose = poz, hide = gizle, slot = StageSlot.Sag };
            kopru.lines[0].stage = new List<StageChange> { S("On") }; kopru.lines[1].stage = new List<StageChange> { S("Gulumser") }; kopru.lines[2].stage = new List<StageChange> { S("Gulumser", true) }; EditorUtility.SetDirty(kopru);
            // --- dua: mezarın başında otururken okunur (ses VNSeslendirme ile bağlanır)
            var mezar = V<StoryNode>("Hikaye/16_Mezarlik"); var dua = Yeni("16b_Dua", mezar); dua.title = "Dua"; dua.background = mezar.background; dua.authorNote = "Nora'nın duası. Mezarlık sahnesinde otururken okunur, ayrıca oynanmaz."; if (dua.lines.Count == 0) dua.lines.Add(new StoryLine { text = "Allah'ım, kardeşim Nova sana emanet. Onu sevginle sar, karanlıkta bırakma. Nur içinde yatsın. Onu çok özlüyorum... ama artık hatırlamaktan korkmuyorum. Âmin.", speaker = V<CharacterDefinition>("Karakterler/Nora") });
            mezar.playedInScene = new List<StoryNode> { dua }; EditorUtility.SetDirty(mezar);
            // --- Tempus'a anı satışı (Büşra, 2026-12-20): seçenek yok, dönme dolap anısı oynar ve satılmış olur
            var f = V<StoryNode>("Hikaye/09_FanuslarinUlkesi"); var satis = Yeni("09d_AniSatisi", f); var vid = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/NoraVN/Video/ANI_DonmeDolap.mp4"); if (!vid) throw new Exception("Dönme dolap videosu yok");
            if (satis.lines.Count == 0)
            {
                if (f.lines.Count != 12) throw new Exception("Tempus satırları beklenenden farklı"); var nora = V<CharacterDefinition>("Karakterler/Nora"); var veda = f.lines[11]; f.lines.RemoveAt(11); satis.next = f.next; f.next = satis;
                satis.lines.Add(new StoryLine { speaker = nora, expression = "Uzgun", text = "Ihh...", pause = .6f }); satis.lines.Add(veda);   // ilk satır: Nora'nın mızmızlanması
                satis.cast = new List<StageChange>(f.cast); satis.cast.AddRange(f.lines.SelectMany(l => l.stage));
            }
            satis.title = "Satılan anı"; satis.background = f.background; satis.memoryVideo = vid; satis.authorNote = "Seçenek yok: Nora anısını satmak zorunda kalır. Video biter, Nora mızmızlanır, Tempus uğurlar."; EditorUtility.SetDirty(f); EditorUtility.SetDirty(satis);
            AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); Debug.Log($"[NoraVN] mektup ve cin bağlandı; denetimde {h.Count} sorun"); VNDenetim.YerTutucular(); sorun = h.Count;
        }
        static int sorun; public static void RunCommandLine() { Uygula(); EditorApplication.Exit(sorun == 0 ? 0 : 1); }
    }
}
