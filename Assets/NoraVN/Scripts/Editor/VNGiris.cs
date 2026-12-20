using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Hikâyenin girişine (0a_Koy) kuş cıvıltısı ve rüzgâr ortam sesi koyar. Ses: Assets/NoraVN/Audio/Giris_Kus_Ruzgar.wav (Nar Ağacı sahnesinin kendi kuş ve rüzgâr seslerinden karışım). Tekrar çalıştırmak güvenli.</summary>
    public static class VNGiris
    {
        public static void RunKur()
        {
            AssetDatabase.Refresh(); var klip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NoraVN/Audio/Giris_Kus_Ruzgar.wav"); var d = AssetDatabase.LoadAssetAtPath<StoryNode>(VNYol.Veri + "/Hikaye/0a_Koy.asset");
            if (!klip || !d) { Debug.LogError("[NoraVN] giriş sesi ya da 0a_Koy bulunamadı"); EditorApplication.Exit(1); return; }
            var i = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(klip)); var s = i.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; i.defaultSampleSettings = s; i.SaveAndReimport();
            d.ambience = klip; d.ambienceVolume = .8f; EditorUtility.SetDirty(d); AssetDatabase.SaveAssets(); Debug.Log("[NoraVN] giriş ortam sesi bağlandı: " + klip.length.ToString("0.0") + " sn"); EditorApplication.Exit(0);
        }
    }
}
