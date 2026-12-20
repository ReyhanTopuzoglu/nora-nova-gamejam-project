using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace NoraVN.EditorTools
{
    /// <summary>Çift tıklayıp denenebilecek Windows sürümü üretir.</summary>
    public static class VNDerleme
    {
        [MenuItem("Tools/Nora VN/Windows sürümü oluştur")]
        public static void Olustur() => Uret();
        public static void RunCommandLine() => EditorApplication.Exit(Uret() ? 0 : 1);
        static bool Uret()
        {
            var ar = System.Environment.GetCommandLineArgs(); int k = System.Array.IndexOf(ar, "-cikti"); string klasor = k >= 0 && k + 1 < ar.Length ? ar[k + 1] : "Prototip";   // oyun açıkken başka klasöre derlemek için
            string yol = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Nora-vn-cikti", klasor, "Nora.exe"));
            // 3B sahnelerin çizim ayarları yalnızca derleme sürerken kullanılmayan kalite düzeylerine konur; yoksa Unity onların gölgelendirici çeşitlerini atar.
            var kalite = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var duzey = kalite.FindProperty("m_QualitySettings"); var ucB = new[] { "Assets/YananEv/Settings/YananEv_URP.asset", "Assets/Mezarlik/Settings/Mezarlik_URP.asset" };
            var eski = ucB.Select((_, i) => duzey.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue).ToArray();
            void Koy(System.Func<int, Object> ne) { kalite.Update(); for (int i = 0; i < ucB.Length; i++) duzey.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = ne(i); kalite.ApplyModifiedPropertiesWithoutUndo(); }
            try { Koy(i => AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(ucB[i]) ?? throw new System.Exception("Bulunamadı: " + ucB[i])); return Derle(yol); } finally { Koy(i => eski[i]); AssetDatabase.SaveAssets(); }
        }
        static bool Derle(string yol)
        {
            var r = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled).ToArray(), yol, BuildTarget.StandaloneWindows64, BuildOptions.None).summary;
            Debug.Log($"[NoraVN] Derleme: {r.result}, {r.totalErrors} hata, {r.totalSize / 1048576} MB, {yol}"); return r.result == BuildResult.Succeeded;
        }
    }
}
