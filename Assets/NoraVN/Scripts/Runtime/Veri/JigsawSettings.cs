using UnityEngine;

namespace NoraVN
{
    /// <summary>Yapboz: girintili çıkıntılı parçalar sürüklenip yerine bırakılır.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Mini Oyun Ayarı/Yapboz", fileName = "Yapboz")]
    public class JigsawSettings : ScriptableObject
    {
        [Tooltip("Tamamlanınca ortaya çıkan görsel.")] public Sprite image;
        [Tooltip("Oyunun arkasında görünen oda görseli. Boş olabilir.")] public Sprite background;
        [Range(2, 6), Tooltip("Az parça daha kolaydır.")] public int columns = 3; [Range(2, 6)] public int rows = 4;
        [Range(0, 1), Tooltip("Çerçevenin içindeki silik kılavuz görselin belirginliği. 0: kılavuz yok.")] public float guide = .15f;
        [Range(.1f, 1), Tooltip("Parça doğru yerine ne kadar yaklaşınca otursun (parça boyuna göre). Büyük değer daha kolaydır.")] public float snap = .45f;
        [TextArea] public string solvedMessage; public AudioClip solvedVoice;
    }
}
