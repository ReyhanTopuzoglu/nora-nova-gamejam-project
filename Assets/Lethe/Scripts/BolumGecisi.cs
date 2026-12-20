using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace LetheGolu
{
    /// <summary>
    /// Sonraki hikâye bölümüne geçiş. Ya "Sonraki Sahne" adı yazılır (Build Settings'te olmalı) ya da "Bolum Bitti" olayına başka bir sistem bağlanır.
    /// Sahne adı boşsa yalnız olay çalışır.
    /// </summary>
    public class BolumGecisi : MonoBehaviour
    {
        public string sonrakiSahne; public UnityEvent bolumBitti;

        public void Gec()
        {
            bolumBitti?.Invoke(); if (string.IsNullOrEmpty(sonrakiSahne)) return;
            if (Application.CanStreamedLevelBeLoaded(sonrakiSahne)) SceneManager.LoadScene(sonrakiSahne); else Debug.LogError($"[Lethe] '{sonrakiSahne}' sahnesi Build Settings'te yok.");
        }
    }
}
