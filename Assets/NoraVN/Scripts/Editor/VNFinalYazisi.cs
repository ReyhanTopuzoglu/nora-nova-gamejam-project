using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>Büşra 2026-12-21: oyun sonunda en yüksek puana göre cümle ("Nova seni çok cesur hatırlıyor." gibi). Cümleler özelliklerin endingText alanındadır.</summary>
    public static class VNFinalYazisi
    {
        public static void RunKur()
        {
            AssetDatabase.Refresh(); foreach (var (ad, m, ac) in new[] { ("Cesaret", "Nova seni çok cesur hatırlıyor.", "Korksa da adım atabilmek."), ("Sefkat", "Nova seni çok şefkatli hatırlıyor.", "Acıyı da sevgiyi de saklamamak."), ("Hafiza", "Nova seni anılarına sahip çıkan biri olarak hatırlıyor.", "Unutmak yerine hatırlamayı seçmek.") })
            { var s = AssetDatabase.LoadAssetAtPath<StatDefinition>($"{VNYol.Veri}/Ozellikler/{ad}.asset"); s.endingText = m; s.description = ac; EditorUtility.SetDirty(s); }
            // Büşra onayladı (21 Aralık): yangın seçimleri puan verir, böylece üç cümle de çıkabilir.
            var yangin = AssetDatabase.LoadAssetAtPath<StoryNode>(VNYol.Veri + "/Hikaye/11_NovaninAnisi.asset");
            foreach (var (metin, ad, puan) in new[] { ("İçeri dal.", "Cesaret", 2), ("Ağlamaya başla.", "Sefkat", 3), ("İnkâr et, kaç.", "Hafiza", 2) })
                yangin.choices.Find(c => c.text == metin).stats = new System.Collections.Generic.List<StatChange> { new StatChange { stat = AssetDatabase.LoadAssetAtPath<StatDefinition>($"{VNYol.Veri}/Ozellikler/{ad}.asset"), amount = puan } };
            EditorUtility.SetDirty(yangin);
            var sahne = EditorSceneManager.OpenScene(VNYol.Oyun); var ui = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include); var so = new SerializedObject(ui); var panel = (GameObject)so.FindProperty("endPanel").objectReferenceValue;
            var y = panel.transform.Find("Pencere/Mesaj").GetComponent<TMPro.TMP_Text>(); so.FindProperty("endText").objectReferenceValue = y; so.ApplyModifiedPropertiesWithoutUndo(); y.rectTransform.sizeDelta = new Vector2(700, 100); EditorUtility.SetDirty(y); EditorSceneManager.SaveScene(sahne);
            AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); VNDil.Eksik(); Debug.Log($"[NoraVN] final yazıları kuruldu, denetimde {h.Count} sorun"); EditorApplication.Exit(h.Count);
        }
    }
}
