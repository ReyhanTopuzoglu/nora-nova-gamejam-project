using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [CreateAssetMenu(menuName = "Nora VN/Karakter", fileName = "Karakter")]
    public class CharacterDefinition : ScriptableObject
    {
        public string id; public string displayName;
        public Color nameColor = Color.white;
        [Tooltip("Görseli henüz gelmemiş, yer tutucu karakter.")] public bool placeholder;
        public StageSlot defaultSlot = StageSlot.Sol;
        [Tooltip("Sahnedeki boyu (1080 piksel yüksekliğe göre).")] public float stageHeight = 880;
        [Tooltip("Ayakların ekranın altına göre yeri.")] public float stageBottom = -60;
        public List<CharacterPose> poses = new List<CharacterPose>();
        public List<CharacterExpression> expressions = new List<CharacterExpression>();
        [Header("Karakter Profili ekranı")]
        public bool showInProfile = true;
        [Tooltip("Hareketli kart sahnesi. Boşsa kartta durağan görsel görünür.")] public CharacterCardStage cardStage;
        [TextArea(2, 6)] public string description;
        [Tooltip("Kartların sırası (küçük olan önde).")] public int cardOrder; [Tooltip("Kartta adın altındaki kısa unvan.")] public string cardTitle; [TextArea(2, 5), Tooltip("Kartın kısa tanıtımı.")] public string cardText; [TextArea(1, 3), Tooltip("Kartın altındaki tek cümle.")] public string quote;
        public List<string> traits = new List<string>();

        public CharacterPose Pose(string poseId)
        {
            foreach (var p in poses) if (p.id == poseId) return p;
            return poses.Count > 0 ? poses[0] : null;
        }
        public Sprite Portrait(string expressionId)
        {
            foreach (var e in expressions) if (e.id == expressionId) return e.portrait;
            return expressions.Count > 0 ? expressions[0].portrait : null;
        }
        public bool HasExpression(string expressionId) => expressions.Exists(e => e.id == expressionId);
        public bool HasPose(string poseId) => poses.Exists(p => p.id == poseId);
    }
}
