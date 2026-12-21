using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Büşra 2026-12-21: köprüdeki ikinci seçenek "Sisin içine seslensin." (cesaret +1). Sonucu 02c düğümüdür, ardından hikâye aynı yerden (03, cin) sürer. Anlatıcı kaydı gelince aynı adla Audio/Ses'e konur ve araç yeniden çalıştırılır.</summary>
    public static class VNKopru
    {
        public const string Secenek = "Sisin içine seslensin.", Sonuc = "Nora sise doğru seslendi. Cevap gelmedi, ama sis bir an durdu."; const string Id = "02c_SiseSeslen", Ses = "Assets/NoraVN/Audio/Ses/VO_02_KirikKopru_N03_Anlatici.wav";
        public static void RunKur()
        {
            AssetDatabase.Refresh(); string H = VNYol.Veri + "/Hikaye/"; var k = AssetDatabase.LoadAssetAtPath<StoryNode>(H + "02_KirikKopru.asset"); var a = AssetDatabase.LoadAssetAtPath<StoryNode>(H + "02a_KenaraYaklas.asset"); var b = AssetDatabase.LoadAssetAtPath<StoryChapter>(VNYol.Veri + "/Bolum01.asset");
            var n = AssetDatabase.LoadAssetAtPath<StoryNode>(H + Id + ".asset"); if (!n) { n = Object.Instantiate(a); n.name = Id; AssetDatabase.CreateAsset(n, H + Id + ".asset"); }
            n.id = Id; n.authorNote = "Köprü seçiminin sonucu: " + Secenek; n.lines.Clear(); n.lines.Add(new StoryLine { text = Sonuc, voice = AssetDatabase.LoadAssetAtPath<AudioClip>(Ses) }); n.next = a.next; EditorUtility.SetDirty(n);
            if (!k.choices.Any(c => c.text == Secenek)) { var ilk = k.choices[0]; k.choices.Add(new StoryChoice { text = Secenek, decisionKey = ilk.decisionKey, stats = ilk.stats.Select(s => new StatChange { stat = s.stat, amount = s.amount }).ToList(), next = n }); EditorUtility.SetDirty(k); }
            if (!b.nodes.Contains(n)) { b.nodes.Insert(b.nodes.IndexOf(a) + 1, n); EditorUtility.SetDirty(b); }
            AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); VNDil.Eksik(); Debug.Log($"[NoraVN] köprüde {k.choices.Count} seçenek; ses {(n.lines[0].voice ? "var" : "bekleniyor")}; denetimde {h.Count} sorun"); EditorApplication.Exit(h.Count);
        }
    }
}
