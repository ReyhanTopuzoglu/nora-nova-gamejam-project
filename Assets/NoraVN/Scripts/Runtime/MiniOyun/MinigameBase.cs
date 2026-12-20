using NoraDili;
using System;
using TMPro;
using UnityEngine;

namespace NoraVN
{
    /// <summary>
    /// Bütün mini oyunların ortak sözleşmesi. Yeni oyun eklemek için: bu sınıftan türet, OnBegin'de kur, bitince Complete() çağır.
    /// Mini oyun hikâyeyi, kaydı ve diğer mini oyunları tanımaz.
    /// </summary>
    public abstract class MinigameBase : MonoBehaviour
    {
        [SerializeField] TMP_Text title, instructions; [SerializeField] protected TMP_Text feedback; bool done;
        public event Action Completed;
        public MinigameDefinition Definition { get; private set; }
        public string Feedback => Dil.Kaynak(feedback);
        public void Begin(MinigameDefinition d) { Definition = d; title.Yaz(d.title); instructions.Yaz(d.instructions); feedback.Yaz(""); OnBegin(); Dil.Etiketle(gameObject); }
        protected abstract void OnBegin();
        protected void Complete() { if (done) return; done = true; Completed?.Invoke(); }
        protected T Settings<T>() where T : ScriptableObject
        {
            if (Definition.settings is T t) return t;
            Debug.LogError($"[NoraVN] {Definition.name}: {typeof(T).Name} ayarı bağlı değil."); return null;
        }
    }
}
