using System;
using UnityEditor;
using UnityEngine;

namespace NarAgaci.EditorTools
{
    /// <summary>Rüzgâr dokularının içe aktarma ayarları ve arka plan malzemesine bağlanması. Sahneye dokunmaz.</summary>
    public static class NarWindSetup
    {
        const string Art = "Assets/NarAgaci/Art";
        const string MatPath = "Assets/NarAgaci/Materials/M_NarWindBackground.mat";

        public static void ApplyCommandLine()
        {
            int code = 0;
            try { Apply(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nar Ağacı/Rüzgâr dokularını uygula")]
        public static void Apply()
        {
            ImportMask(Art + "/Nar_WindMask.png");
            ImportMask(Art + "/Nar_WindCells.png");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (!mat) throw new Exception("Malzeme bulunamadı: " + MatPath);
            mat.shader = Shader.Find("NarAgaci/WindSprite");
            mat.SetTexture("_WindMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Nar_WindMask.png"));
            mat.SetTexture("_WindCells", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Nar_WindCells.png"));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            Debug.Log("[NarAgaci] Rüzgâr dokuları uygulandı.");
        }

        public static void ImportMask(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!ti) { AssetDatabase.ImportAsset(path); ti = (TextureImporter)AssetImporter.GetAtPath(path); }
            if (!ti) throw new Exception("Doku bulunamadı: " + path);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false;
            ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.SaveAndReimport();
        }
    }
}
