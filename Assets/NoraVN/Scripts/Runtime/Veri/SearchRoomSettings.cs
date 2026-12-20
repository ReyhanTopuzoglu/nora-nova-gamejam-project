using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    public enum HotspotKind { [InspectorName("İnceleme")] Inceleme, Anahtar, [InspectorName("Kapı")] Kapi }
    [Serializable] public class Hotspot
    {
        public string name; public HotspotKind kind;
        [Tooltip("Görseldeki yeri, 1920x1080'e göre: sol, üst, genişlik, yükseklik.")] public Rect area;
        [TextArea, Tooltip("Tıklanınca görünen metin. Kapıda: anahtar yokken görünen metin.")] public string message; [Tooltip("Metnin seslendirmesi. Boş olabilir.")] public AudioClip voice;
    }
    /// <summary>Odada anahtar arama: hangi görsel, nerelere tıklanır, ne yazar.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Anahtar Arama", fileName = "AnahtarArama")]
    public class SearchRoomSettings : ScriptableObject
    {
        public Sprite background;
        public List<Hotspot> hotspots = new List<Hotspot>();
        [Header("Anahtar")]
        [Tooltip("Anahtar alınınca köşede görünen simge.")] public Sprite keyIcon;
        [Tooltip("Anahtar alınınca görseldeki anahtarın üstünü örten parça.")] public Sprite keyTakenPatch;
        [Tooltip("Parçanın yeri, 1920x1080'e göre: sol, üst, genişlik, yükseklik.")] public Rect patchArea;
        [Header("Metinler")]
        [TextArea] public string startMessage, hintMessage, openMessage;
        [Tooltip("Anahtar bu kadar saniye bulunamazsa ipucu çıkar ve anahtar parlar. 0: ipucu yok.")] public float hintAfterSeconds = 25;
    }
}
