using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Bir mini oyunun hikâyeye bağlandığı kayıt: hangi prefab, hangi ayar, kaç puan.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun", fileName = "MiniOyun")]
    public class MinigameDefinition : ScriptableObject
    {
        public string id; public string title; [TextArea] public string instructions;
        public MinigameBase prefab;
        [Tooltip("Oyuna özel ayar dosyası (puzzle görseli, yol haritası, şifre...).")] public ScriptableObject settings;
        public List<StatChange> rewards = new List<StatChange>();
        [Tooltip("İçeriği geçici.")] public bool placeholder;
    }
}
