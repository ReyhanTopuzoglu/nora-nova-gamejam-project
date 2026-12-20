using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>E ile kullanılabilen her şeyin ortak tabanı (labirentteki Etkilesimli yapısının 3B karşılığı). Nesnede ya da altında bir Collider bulunmalı.</summary>
    public abstract class Etkilesimli : MonoBehaviour
    {
        /// <summary>Göstergede E'nin yanında çıkan kısa yazı.</summary>
        public abstract string Ipucu { get; }
        public virtual bool Etkin => isActiveAndEnabled;
        public abstract void Etkiles(OyuncuEtkilesimi oyuncu);
    }
}
