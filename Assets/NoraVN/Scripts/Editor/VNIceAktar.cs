using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace NoraVN.EditorTools
{
    /// <summary>Yalnızca Assets/NoraVN/Art altındaki görsellerin içe aktarma ayarı ve yazı tipi.</summary>
    public class VNGorselAyari : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(VNYol.Sanat)) return;
            var t = (TextureImporter)assetImporter; if (!t.importSettingsMissing) return;   // elle değiştirilen ayarları ezme
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.filterMode = FilterMode.Bilinear;
            bool ui = assetPath.Contains("/UI/"); t.mipmapEnabled = !assetPath.Contains("/Backgrounds/"); t.textureCompression = ui ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            string n = Path.GetFileNameWithoutExtension(assetPath); if (n == "UI_Panel" || n == "UI_Dugme" || n == "UI_DugmeCizgi") t.spriteBorder = new Vector4(32, 32, 32, 32);
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
        }
    }
    public static class VNFont
    {
        const string Harfler = " ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZabcçdefgğhıijklmnoöpqrsştuüvwxyz0123456789.,:;!?'\"()[]{}%+-_*/&#@=<>…•–—“”‘’âîûÂÎÛ";
        public static TMP_FontAsset Al()
        {
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(VNYol.YaziTipi); if (f) return f;
            var kaynak = AssetDatabase.LoadAssetAtPath<Font>(VNYol.Font + "/CormorantGaramond-SemiBoldItalic.ttf");
            f = TMP_FontAsset.CreateFontAsset(kaynak, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic); f.name = "VN_Cormorant SDF";
            AssetDatabase.CreateAsset(f, VNYol.YaziTipi); f.material.name = "VN_Cormorant Material"; f.atlasTexture.name = "VN_Cormorant Atlas"; AssetDatabase.AddObjectToAsset(f.material, f); AssetDatabase.AddObjectToAsset(f.atlasTexture, f);
            if (!f.TryAddCharacters(Harfler, out string eksik)) Debug.LogWarning("[NoraVN] Yazı tipinde olmayan harfler: " + eksik);
            var yedek = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"); if (yedek) f.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { yedek };
            EditorUtility.SetDirty(f); AssetDatabase.SaveAssets(); return f;
        }
    }
}
