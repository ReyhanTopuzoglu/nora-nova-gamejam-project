using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Yer tutucu arka planların gerçek görseli gelmişse (Art/Backgrounds/BG_kimlik.png) onu bağlar ve yer tutucu işaretini kaldırır.</summary>
    public static class VNGorselBagla
    {
        [MenuItem("Tools/Nora VN/Yeni arka planları bağla")]
        public static void Bagla()
        {
            foreach (var g in AssetDatabase.FindAssets("t:BackgroundDefinition", new[] { VNYol.Veri }))
            {
                var b = AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (!b.placeholder) continue;
                var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{VNYol.Sanat}/Backgrounds/BG_{b.id}.png"); if (!s) continue;
                b.sprite = s; b.placeholder = false; EditorUtility.SetDirty(b); Debug.Log("[NoraVN] Arka plan bağlandı: " + b.title);
            }
            AssetDatabase.SaveAssets(); VNDenetim.Denetle();
        }
        public static void RunCommandLine() { Bagla(); EditorApplication.Exit(0); }
    }
}
