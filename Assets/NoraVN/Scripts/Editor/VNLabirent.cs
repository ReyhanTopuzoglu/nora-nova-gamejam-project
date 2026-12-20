using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Lumi labirentini projeye tanıtır: katmanlar, derinlik sırası için ikinci 2B çizici, sahne listesi ve hikâye düğümleri. Yeniden çalıştırmak yazılmış metinlere dokunmaz.</summary>
    public static class VNLabirent
    {
        public const string Sahne = "Assets/Labirent/Scenes/LumiLabirent.unity"; const string Cizici = "Assets/Settings/Renderer2D_Labirent.asset";
        static readonly string[] Siralama = { "Zemin", "ZeminSus", "Duvar", "DuvarSus", "Nesneler", "Efekt" };   // kimlikler labirent projesindekiyle aynı: 1000'den başlar
        public static void RunCommandLine() { Bagla(); EditorApplication.Exit(0); }

        [MenuItem("Tools/Nora VN/Labirenti hikâyeye bağla")]
        public static void Bagla()
        {
            AssetDatabase.Refresh(); Katmanlar(); CiziciKur();
            if (!EditorBuildSettings.scenes.Any(s => s.path == Sahne)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Sahne, true)).ToArray();
            VNVeri.Kur(); AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); VNDenetim.YerTutucular(); Debug.Log($"[NoraVN] Labirent hikâyeye bağlandı, denetimde {h.Count} sorun");
        }
        static void Katmanlar()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = so.FindProperty("layers");
            foreach (var (no, ad) in new[] { (8, "Oyuncu"), (9, "Duvar"), (10, "Etkilesim") }) { var p = l.GetArrayElementAtIndex(no); if (p.stringValue != "" && p.stringValue != ad) throw new System.Exception($"{no}. katman dolu: {p.stringValue}"); p.stringValue = ad; }
            var s = so.FindProperty("m_SortingLayers");
            for (int i = 0; i < Siralama.Length; i++)
            {
                bool var_ = false; for (int k = 0; k < s.arraySize; k++) var_ |= s.GetArrayElementAtIndex(k).FindPropertyRelative("name").stringValue == Siralama[i]; if (var_) continue;
                s.InsertArrayElementAtIndex(s.arraySize); var e = s.GetArrayElementAtIndex(s.arraySize - 1); e.FindPropertyRelative("name").stringValue = Siralama[i]; e.FindPropertyRelative("uniqueID").intValue = 1000 + i; e.FindPropertyRelative("locked").boolValue = false;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        /// <summary>Nora nesnelerin önünden ve arkasından geçtiği için labirentte y ekseni sıralaması gerekir. Diğer sahneler birinci çiziciyi kullanmayı sürdürür.</summary>
        static void CiziciKur()
        {
            if (!AssetDatabase.LoadMainAssetAtPath(Cizici)) AssetDatabase.CopyAsset("Assets/Settings/Renderer2D.asset", Cizici);
            var r = AssetDatabase.LoadMainAssetAtPath(Cizici); var so = new SerializedObject(r); so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis; so.FindProperty("m_TransparencySortAxis").vector3Value = Vector3.up; so.ApplyModifiedPropertiesWithoutUndo();
            var u = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/UniversalRP.asset")); var l = u.FindProperty("m_RendererDataList");
            for (int i = 0; i < l.arraySize; i++) if (l.GetArrayElementAtIndex(i).objectReferenceValue == r) return;
            if (l.arraySize != 1) throw new System.Exception("Beklenmeyen çizici listesi"); l.InsertArrayElementAtIndex(1); l.GetArrayElementAtIndex(1).objectReferenceValue = r; u.ApplyModifiedPropertiesWithoutUndo();   // köprü kamerayı 1 numaraya geçirir
        }
    }
}
