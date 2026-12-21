using UnityEngine;

namespace NoraVN
{
    /// <summary>Puanlanan bir karakter özelliği. Yeni özellik: yeni asset oluştur ve GameConfig listesine ekle.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Özellik", fileName = "Ozellik")]
    public class StatDefinition : ScriptableObject
    {
        [Tooltip("Kayıtta kullanılan ad. Oyun yayımlandıktan sonra değiştirme.")] public string id;
        public string displayName; [TextArea] public string description;
        [TextArea, Tooltip("Oyunun sonunda bu özellik en yüksekse çıkan cümle.")] public string endingText;
        public int startValue = 0, minValue = 0, maxValue = 100;
        public Color color = new Color(.87f, .73f, .52f);
    }
}
