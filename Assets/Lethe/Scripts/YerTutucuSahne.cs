using UnityEngine;
using UnityEngine.SceneManagement;

namespace LetheGolu
{
    /// <summary>Önizlemede geçişin çalıştığını gösteren boş sahne. Gerçek bölüm gelince kullanılmaz.</summary>
    public class YerTutucuSahne : MonoBehaviour
    {
        public string geri;
        void Update() { if (Girdi.Onay) SceneManager.LoadScene(geri); else if (Girdi.Cikis) Application.Quit(); }
    }
}
