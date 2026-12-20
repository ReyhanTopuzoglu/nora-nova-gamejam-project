using UnityEngine;

namespace NoraVN
{
    /// <summary>Kaydırma bulmacası: 3x3 tabloda 8 parça ve bir boşluk.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Kaydırma Bulmacası", fileName = "KaydirmaBulmacasi")]
    public class SlidingPuzzleSettings : ScriptableObject
    {
        [Tooltip("Tamamlanınca ortaya çıkan tablo.")] public Sprite image;
        [Tooltip("Oyunun arkasında görünen oda görseli. Boş olabilir.")] public Sprite background;
        [Range(2, 5), Tooltip("3: 8 parça. 4: 15 parça.")] public int size = 3;
        [Range(5, 300), Tooltip("Karıştırırken yapılan rastgele kaydırma sayısı. Az sayı daha kolaydır; bulmaca her zaman çözülebilir.")] public int shuffleMoves = 60;
        [TextArea] public string solvedMessage;
    }
}
