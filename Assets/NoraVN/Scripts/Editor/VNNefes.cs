using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Büşra'nın 2026-12-21 isteği: yanan evde 10 saniyelik nefes süresi dolunca Nora evden çıkar; ardından iç sesi, anlatıcı (yığılıp ağlar, sonra bayılır),
    /// ağlama ve düşme sesi gelir. Nora'nın cümlesi Büşra'nındır, değişmez. Eski satır ("Nora artık o günü hatırlıyordu.") en sonda kalır.
    /// Kayıtlar gelince aynı adlarla Audio/Ses'e konur, bu araç yeniden çalıştırılır (yeniden çalıştırmak güvenli).
    /// </summary>
    public static class VNNefes
    {
        public const string IcSes = "Çıkmak zorunda kaldım... Duman çok boğucuydu.", Yigildi = "Nora yere yığıldı ve ağlamaya başladı.", Bayildi = "Ardından bayıldı.";
        const string Ses = "Assets/NoraVN/Audio/Ses/", Aglama = "Assets/NoraVN/Audio/Nora_Aglama.wav", Dusme = "Assets/NoraVN/Audio/Nora_Bayilma_Dusus.wav";

        public static void RunKur()
        {
            int k = 0;
            try
            {
                AssetDatabase.Refresh(); var n = AssetDatabase.LoadAssetAtPath<StoryNode>($"{VNYol.Veri}/Hikaye/11e_YananEv.asset"); var nora = AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{VNYol.Veri}/Karakterler/Nora.asset");
                if (!n || !nora) throw new Exception("11e_YananEv ya da Nora bulunamadı");
                var eski = n.lines.FirstOrDefault(l => l.text == "Nora artık o günü hatırlıyordu."); if (eski == null) throw new Exception("11e'nin eski satırı bulunamadı");
                StoryLine Bul(string m) => n.lines.FirstOrDefault(l => l.text == m);
                var a = Bul(IcSes) ?? new StoryLine { text = IcSes }; var b = Bul(Yigildi) ?? new StoryLine { text = Yigildi }; var c = Bul(Bayildi) ?? new StoryLine { text = Bayildi };
                a.speaker = nora; a.expression = "Uzgun"; a.pause = .6f; a.voice = Klip(Ses + "VO_11e_YananEv_N01_NoraIc.wav");
                b.speaker = null; b.voice = Klip(Ses + "VO_11e_YananEv_N02_Anlatici.wav"); b.sound = null;   // Büşra 2026-12-21: ağlama sesi kaldırıldı
                c.speaker = null; c.voice = Klip(Ses + "VO_11e_YananEv_N03_Anlatici.wav"); c.sound = Klip(Dusme);
                eski.pause = 1.8f;   // bayıldıktan sonra kısa bir sessizlik
                n.lines = new List<StoryLine> { a, b, c, eski };
                n.cast = new List<StageChange>();   // Nora yere yığılıp bayılırken ayakta gülümseyen görseli sahnede durmasın; iç ses yalnızca kutuda
                n.authorNote = "3B sahne (Assets/YananEv): Nora'nın 10 saniyelik nefes süresi var; merdivene varınca kirişler düşer. Süre dolunca Nora evden çıkar, ekran kararır. Ardından iç sesi, anlatıcı (ağlama sesiyle), bayılma (düşme sesiyle).";
                EditorUtility.SetDirty(n); AssetDatabase.SaveAssets();
                Debug.Log($"[NoraVN] nefes satırları yerleşti; ses: iç ses {(a.voice ? "var" : "bekleniyor")}, anlatıcı {(b.voice ? "var" : "bekleniyor")}/{(c.voice ? "var" : "bekleniyor")}, ağlama {(b.sound ? "var" : "bekleniyor")}, düşme {(c.sound ? "var" : "yok")}");
                var h = VNDenetim.Hatalar(); foreach (var x in h) Debug.LogError("[NoraVN] " + x); k = h.Count == 0 ? 0 : 1; VNDil.Eksik();
            }
            catch (Exception e) { Debug.LogException(e); k = 1; }
            EditorApplication.Exit(k);
        }
        /// <summary>Büşra 2026-12-21: yanan evdeki nefes sayacına gittikçe hızlanan tik tak. Cep saatinin seslerini sahnedeki NefesSuresi'ne bağlar (sahnenin geri kalanına dokunmaz).</summary>
        public static void RunTikTak()
        {
            int k = 1;
            try
            {
                AssetDatabase.Refresh(); var sahne = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/YananEv/Scenes/YananEv_BirinciKat.unity");
                var m = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x && x.GetType().Name == "NefesSuresi");
                var tik = Klip("Assets/Audio/SFX/PH_SFX_Tick.wav"); var tak = Klip("Assets/Audio/SFX/PH_SFX_Tock.wav"); if (!tik || !tak) throw new Exception("tik/tak sesi bulunamadı");
                var so = new SerializedObject(m); so.FindProperty("tik").objectReferenceValue = tik; so.FindProperty("tak").objectReferenceValue = tak; so.ApplyModifiedPropertiesWithoutUndo();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sahne); if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sahne)) throw new Exception("sahne kaydedilemedi");
                Debug.Log("[NoraVN] tik tak nefes sayacına bağlandı"); k = 0;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(k);
        }
        static AudioClip Klip(string yol) => File.Exists(yol) ? AssetDatabase.LoadAssetAtPath<AudioClip>(yol) : null;
    }
}
