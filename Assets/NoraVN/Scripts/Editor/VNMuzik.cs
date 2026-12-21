using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Büşra'nın 2026-12-21 isteği: ikinci evrende köprü göründüğü andan itibaren arkada sakince oyun müziği (Assets/NoraVN/Audio/Muzik_IkinciEvren.mp3).
    /// 01'den 14'e bütün düğümlere aynı müzik yazılır (kayıttan ortasına dönülünce de çalsın); hastane ve mezarlık gerçek dünyadır, sessiz kalır.
    /// Konuşma ve efekt sırasında kısılması AudioManager'dadır. Tekrar çalıştırmak güvenli.
    /// </summary>
    public static class VNMuzik
    {
        public const string Yol = "Assets/NoraVN/Audio/Muzik_IkinciEvren.mp3";
        /// <summary>Müziğin çaldığı düğüm mü (ikinci evren: 01 ile 14 arası; 00..., 0a..., 15, 16 dışarıda).</summary>
        public static bool IkinciEvrende(string id) => id.Length > 1 && int.TryParse(id.Substring(0, 2), out int n) && n >= 1 && n <= 14;

        public const string Gerilim = "Assets/NoraVN/Audio/Muzik_Gerilim.wav", Kus = "Assets/NoraVN/Audio/Giris_Kus_Ruzgar.wav", MezarKus = "Assets/NoraVN/Audio/Mezarlik_Kuslar.wav";
        /// <summary>Düğümde çalması gereken müzik: anı satışından (09d) yangının sonuna (11e) kadar gerilim, ikinci evrenin kalanında oyun müziği, gerçek dünyada sessizlik.</summary>
        public static string Beklenen(string id) => !IkinciEvrende(id) ? null : id.StartsWith("09d") || id.StartsWith("11") ? "Muzik_Gerilim" : "Muzik_IkinciEvren";

        /// <summary>Müziğin düzeyini, baş ve son boşluğunu yazar; konuşma kayıtlarıyla karşılaştırır.</summary>
        public static void RunOlc()
        {
            AssetDatabase.Refresh(); Ayarla(AudioClipLoadType.DecompressOnLoad); var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Yol); c.LoadAudioData(); int ch = c.channels, hz = c.frequency; var d = new float[c.samples * ch]; c.GetData(d, 0);
            float Rms(int s0, int n) { double t = 0; int a = Mathf.Max(0, s0 * ch), b = Mathf.Min(d.Length, a + n * ch); for (int i = a; i < b; i++) t += d[i] * d[i]; return Mathf.Sqrt((float)(t / Mathf.Max(1, b - a))); }
            float tepe = 0; foreach (var x in d) tepe = Mathf.Max(tepe, Mathf.Abs(x));
            Debug.Log($"[NoraVN] müzik {c.length:F1} sn, {hz} Hz, {ch} kanal, tepe {tepe:F3}, rms {Rms(0, c.samples):F4}");
            Debug.Log("[NoraVN] baş (0,25 sn): " + string.Join(" ", Enumerable.Range(0, 16).Select(i => Rms(i * hz / 4, hz / 4).ToString("F4")))); Debug.Log("[NoraVN] son (0,25 sn): " + string.Join(" ", Enumerable.Range(0, 24).Select(i => Rms(c.samples - (24 - i) * hz / 4, hz / 4).ToString("F4"))));
            Debug.Log("[NoraVN] 20 sn'lik parçalar: " + string.Join(" ", Enumerable.Range(0, (int)(c.length / 20) + 1).Select(i => Rms(i * 20 * hz, 20 * hz).ToString("F3")))); EditorApplication.Exit(0);
        }
        static void Ayarla(AudioClipLoadType tur) { var i = (AudioImporter)AssetImporter.GetAtPath(Yol); var s = i.defaultSampleSettings; s.loadType = tur; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f; i.defaultSampleSettings = s; i.SaveAndReimport(); }
        public static void RunKur()
        {
            AssetDatabase.Refresh(); Ayarla(AudioClipLoadType.Streaming); var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(Yol); var ad = new List<string>(); foreach (var y in new[] { Gerilim, MezarKus }) { var im = (AudioImporter)AssetImporter.GetAtPath(y); var os = im.defaultSampleSettings; os.loadType = AudioClipLoadType.Streaming; im.defaultSampleSettings = os; im.SaveAndReimport(); }
            var gerilim = AssetDatabase.LoadAssetAtPath<AudioClip>(Gerilim); var kus = AssetDatabase.LoadAssetAtPath<AudioClip>(Kus); var mezarKus = AssetDatabase.LoadAssetAtPath<AudioClip>(MezarKus);
            foreach (var g in AssetDatabase.FindAssets("t:StoryNode", new[] { VNYol.Veri + "/Hikaye" }))
            {
                var n = AssetDatabase.LoadAssetAtPath<StoryNode>(AssetDatabase.GUIDToAssetPath(g)); bool var_ = IkinciEvrende(n.name); if (!var_ && !(n.name.StartsWith("15") || n.name.StartsWith("16"))) continue;
                n.music = !var_ ? null : Beklenen(n.name) == "Muzik_Gerilim" ? gerilim : klip; n.keepMusic = var_; EditorUtility.SetDirty(n); if (var_) ad.Add(n.name);
            }
            // baştan düşüşe kadar kuşlar: köy (VNGiris), nar ağacından sonra ve nar anısı; evin içi 3B sahnededir
            foreach (var a in new[] { "0b_NarAgaci", "0c_NarAnisi" }) { var n = AssetDatabase.LoadAssetAtPath<StoryNode>($"{VNYol.Veri}/Hikaye/{a}.asset"); n.ambience = kus; n.ambienceVolume = .8f; EditorUtility.SetDirty(n); }
            var dua = AssetDatabase.LoadAssetAtPath<StoryNode>(VNYol.Veri + "/Hikaye/16b_Dua.asset"); dua.ambience = mezarKus; dua.ambienceVolume = .5f; EditorUtility.SetDirty(dua);
            Sahneler(kus, mezarKus);
            AssetDatabase.SaveAssets(); Debug.Log($"[NoraVN] müzik {ad.Count} düğüme bağlandı: {string.Join(", ", ad)}"); EditorApplication.Exit(klip && gerilim && kus && mezarKus && ad.Count > 0 ? 0 : 1);
        }
        /// <summary>Evde dışarıdan gelen boğuk kuşlar, mezarlıkta duyulur kuşlar. Sahnelerin geri kalanına dokunmaz. 3B kodlar başka derlemededir, tür adıyla bulunur.</summary>
        static void Sahneler(AudioClip kus, AudioClip mezarKus)
        {
            AudioSource Kaynak(string ad, AudioClip c, float ses) { var g = GameObject.Find(ad); if (!g) g = new GameObject(ad); var s = g.GetComponent<AudioSource>(); if (!s) s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = true; s.spatialBlend = 0; s.volume = ses; return s; }
            void Yaz() { var a = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(a); if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(a)) throw new System.Exception("sahne kaydedilemedi: " + a.name); }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/TerkEv/Scenes/NoraEvi.unity"); var ev = Kaynak("DisKuslar", kus, .45f); var lp = ev.GetComponent<AudioLowPassFilter>(); if (!lp) lp = ev.gameObject.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 16000;
            var tur = System.Type.GetType("Nora.TerkEv.DisKuslar, Assembly-CSharp", true); var k = ev.GetComponent(tur); if (!k) k = ev.gameObject.AddComponent(tur);
            var so = new SerializedObject(k); so.FindProperty("dusus").objectReferenceValue = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x && x.GetType().Name == "SaatVeDusus"); so.ApplyModifiedPropertiesWithoutUndo(); Yaz();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Mezarlik/Scenes/Mezarlik.unity"); var uzak = GameObject.Find("UzakKuslar"); uzak.GetComponent<AudioSource>().volume = .4f; Kaynak("YakinKuslar", mezarKus, .4f); Yaz();
        }
    }
}
