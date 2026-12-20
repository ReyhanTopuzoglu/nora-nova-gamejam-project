using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [CreateAssetMenu(menuName = "Nora VN/Arka Plan", fileName = "ArkaPlan")]
    public class BackgroundDefinition : ScriptableObject
    {
        public string id; public string title; public Sprite sprite;
        [Tooltip("Görseli henüz gelmemiş, yer tutucu arka plan.")] public bool placeholder;
        [Tooltip("Görselin içinde zaten çizili olan karakterler. Sahneye ikinci kez eklenmezler.")] public List<CharacterDefinition> paintedCharacters = new List<CharacterDefinition>();
        [TextArea] public string note;
    }
}
