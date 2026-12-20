using UnityEditor;
using UnityEngine;

namespace AniAgaci.EditorTools
{
    /// <summary>Ana süreler tek yerde: önizleme kaydırıcısı, kurdelenin zamanları ve esinti gücü.</summary>
    [CustomEditor(typeof(AgacSekans))]
    public class AgacSekansEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var s = (AgacSekans)target;
            EditorGUILayout.LabelField($"Toplam süre: {s.Sure / Mathf.Max(.01f, s.hiz):0.0} sn", EditorStyles.boldLabel);
            if (Application.isPlaying) { if (GUILayout.Button("Baştan oynat")) s.Oynat(); }
            else
            {
                EditorGUI.BeginChangeCheck(); float p = EditorGUILayout.Slider("Önizleme (sn)", s.onizleme, 0, s.Sure);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(s, "Önizleme"); s.onizleme = p; Goster(s); }
            }
            if (s.anaKurdele) Alanlar(s, s.anaKurdele, "Ana kurdele", "savrulma", "kurtulma", "ucusSuresi", "donusTuru", "dalga", "rastlanti");
            if (s.ruzgar) Alanlar(s, s.ruzgar, "Esinti", "guc", "genelGuc", "hiz", "dalMiktari");
            EditorGUILayout.Space(); EditorGUI.BeginChangeCheck(); DrawDefaultInspector(); if (EditorGUI.EndChangeCheck()) Goster(s);
        }

        static void Alanlar(AgacSekans s, Object o, string baslik, params string[] ad)
        {
            EditorGUILayout.Space(); EditorGUILayout.LabelField(baslik, EditorStyles.boldLabel);
            var so = new SerializedObject(o); so.Update();
            foreach (var a in ad) EditorGUILayout.PropertyField(so.FindProperty(a));
            if (so.ApplyModifiedProperties()) Goster(s);
        }

        static void Goster(AgacSekans s)
        {
            if (Application.isPlaying) return;
            s.Evaluate(Mathf.Clamp(s.onizleme, 0, s.Sure)); SceneView.RepaintAll(); EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
