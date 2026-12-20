using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Eski evin 3B sahnesini (Assets/TerkEv/Scenes/NoraEvi) hikâyeye bağlar (2026-12-20, Büşra istedi). Nar ağacı anısından sonra gelir, düşüşle biter, köprüde sürer.
    /// Evin 2B düğümleri silinmez: metinleri ve sesleri 3B sahnede onlardan okunur, o düğümlerde kalmış eski kayıtlar da açılır. Yeniden çalıştırmak güvenli.
    /// </summary>
    public static class VNEv3B
    {
        const string Sahne = "Assets/TerkEv/Scenes/NoraEvi.unity";
        static T V<T>(string yol) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>($"{VNYol.Veri}/{yol}.asset"); if (!a) throw new Exception("Bulunamadı: " + yol); return a; }
        static StoryNode Dugum(string id) => V<StoryNode>("Hikaye/" + id);

        [MenuItem("Tools/Nora VN/3B evi bağla")]
        public static void Bagla()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Sahne)) throw new Exception("Sahne yok: " + Sahne);
            if (!EditorBuildSettings.scenes.Any(s => s.path == Sahne)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Sahne, true)).ToArray();
            string yol = VNYol.Veri + "/Hikaye/00a0_NoraEvi3B.asset"; var n = AssetDatabase.LoadAssetAtPath<StoryNode>(yol); if (!n) { n = ScriptableObject.CreateInstance<StoryNode>(); AssetDatabase.CreateAsset(n, yol); }
            var koridor = Dugum("00a_EvKoridor"); var dusus = Dugum("00d_Dusus"); n.id = "00a0_NoraEvi3B"; n.title = koridor.title; n.authorNote = "Eski ev, 3B. Anahtar, tablo yapbozu, çatı katı, saat ve düşüş tek sahnede oynanır. Metinler ve sesler 'Played In Scene' listesindeki düğümlerden gelir.";
            n.background = koridor.background; n.cutsceneScene = "NoraEvi"; n.cutsceneMinSeconds = 0; n.playedInScene = new List<StoryNode> { koridor, Dugum("00b_TabloOdasi"), Dugum("00b1_Merdiven"), Dugum("00c_CatiKati"), Dugum("00c1_SaatiAlma") }; n.next = dusus.next; EditorUtility.SetDirty(n);
            var ani = Dugum("0c_NarAnisi"); if (ani.next != koridor && ani.next != n) throw new Exception("Nar anısından sonra beklenmeyen düğüm: " + ani.next); ani.next = n; EditorUtility.SetDirty(ani);
            var b = V<StoryChapter>("Bolum01"); if (!b.nodes.Contains(n)) b.nodes.Insert(b.nodes.IndexOf(koridor), n); EditorUtility.SetDirty(b); AssetDatabase.SaveAssets();
            var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); Debug.Log($"[NoraVN] 3B ev bağlandı; denetimde {h.Count} sorun"); sorun = h.Count;
        }
        static int sorun; public static void RunCommandLine() { Bagla(); EditorApplication.Exit(sorun == 0 ? 0 : 1); }
    }
}
