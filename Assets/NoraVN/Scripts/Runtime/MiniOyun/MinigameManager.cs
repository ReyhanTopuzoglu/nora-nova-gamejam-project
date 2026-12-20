using System;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Hikâyeden gelen mini oyunu açar, bitince kapatıp hikâyeye haber verir.</summary>
    public class MinigameManager : MonoBehaviour
    {
        [SerializeField] RectTransform layer;
        public MinigameBase Active { get; private set; }
        public void Launch(MinigameDefinition d, Action finished)
        {
            if (!d.prefab) { Debug.LogWarning($"[NoraVN] {d.name}: prefab bağlı değil, mini oyun atlandı."); finished(); return; }
            var g = Active = Instantiate(d.prefab, layer); g.Completed += () => { Active = null; Destroy(g.gameObject); finished(); }; g.Begin(d);
        }
    }
}
