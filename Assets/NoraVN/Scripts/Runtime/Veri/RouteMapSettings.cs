using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    [Serializable] public class RouteStop
    {
        public string name;
        [Tooltip("Haritadaki yeri: 0-1 arası (sol alt 0,0).")] public Vector2 position;
        [Tooltip("Bu duraktan gidilebilen durakların sıra numaraları.")] public List<int> exits = new List<int>();
        [Tooltip("Yanlış yol: oyuncu uyarı alır ve önceki durağa döner.")] public bool wrong;
        [TextArea, Tooltip("Durağa varınca görünen metin (ipucu ya da yanlış yol uyarısı).")] public string message;
    }
    /// <summary>Yeni harita: bu türden yeni bir asset oluştur ve mini oyun tanımına bağla.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Yol Haritası", fileName = "YolHaritasi")]
    public class RouteMapSettings : ScriptableObject
    {
        public Sprite background; public int startStop, goalStop;
        public List<RouteStop> stops = new List<RouteStop>();
        [TextArea] public string goalMessage;
    }
}
