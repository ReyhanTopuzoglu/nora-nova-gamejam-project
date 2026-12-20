using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Çatı katının ışıklarını yalnızca oyuncu merdivenin üstündeyken yakar; aşağıda duvarların içinden sızmaz ve boşuna çizilmez.</summary>
    public class KatIsigi : MonoBehaviour
    {
        public Transform oyuncu; public GameObject isiklar; [Tooltip("Oyuncu bu yüksekliği geçince yanar (m)")] public float yukseklik = 1.5f;
        void Update() { bool a = oyuncu.position.y > yukseklik; if (isiklar.activeSelf != a) isiklar.SetActive(a); }
    }
}
