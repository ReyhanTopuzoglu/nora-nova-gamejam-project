using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [Serializable] public class ClockClue { public string title; [TextArea] public string text; }
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Saat Şifresi", fileName = "SaatSifresi")]
    public class ClockCodeSettings : ScriptableObject
    {
        [Tooltip("Dört rakam, iki nokta olmadan.")] public string code = "0859";
        [Tooltip("Saatin gösterdiği zaman.")] public int clockHour = 8, clockMinute = 59;
        public Sprite background; public List<ClockClue> clues = new List<ClockClue>();
        [TextArea] public string wrongMessage, rightMessage; public AudioClip rightVoice;
        [Tooltip("Kaç yanlıştan sonra ek ipucu gösterilsin. 0: hiç.")] public int hintAfter = 3; [TextArea] public string extraHint;
    }
}
