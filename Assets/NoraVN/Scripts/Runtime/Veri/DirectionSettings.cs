using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [Serializable] public class DirectionOption { public string title; public Sprite image; public bool correct; [TextArea, Tooltip("Yanlış seçilince görünen yazı.")] public string wrongText; public AudioClip wrongVoice; }
    /// <summary>Objelerden birini seçtiren soru. Yanlış seçimde oyuncu yeniden seçer.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Yön Seçimi", fileName = "YonSecimi")]
    public class DirectionSettings : ScriptableObject { public Sprite background; public List<DirectionOption> options = new List<DirectionOption>(); }
}
