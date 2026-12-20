using UnityEngine;

namespace LumiLabirent
{
    /// <summary>E ile kullanılabilen her şeyin ortak tabanı. Nesnede "Etkilesim" katmanında bir tetikleyici bulunmalı.</summary>
    public abstract class Etkilesimli : MonoBehaviour
    {
        [Tooltip("E işaretinin nesneye göre yeri")] public Vector2 isaretKaymasi = new Vector2(0, 2.4f);
        public virtual bool Etkin => enabled;
        public Vector2 IsaretNoktasi => (Vector2)transform.position + isaretKaymasi;
        public abstract void Etkiles();
        public virtual void Yaklasildi() { }
        public virtual void Uzaklasildi() { }
    }
}
