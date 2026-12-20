using UnityEngine;

namespace NoraVN
{
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Anı Puzzle", fileName = "AniPuzzle")]
    public class MemoryPuzzleSettings : ScriptableObject
    {
        [Tooltip("Parçalara ayrılacak anı görseli.")] public Sprite image;
        public bool placeholderImage;
        [Range(2, 8)] public int columns = 4; [Range(2, 6)] public int rows = 3;
        [TextArea, Tooltip("Puzzle bitince anı sahnesinde görünen metin.")] public string memoryCaption;
        [Tooltip("Anı sahnesinin en kısa süresi (saniye).")] public float memorySeconds = 3;
    }
}
