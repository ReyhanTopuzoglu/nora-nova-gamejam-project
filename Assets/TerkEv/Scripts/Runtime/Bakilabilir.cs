using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Yakından bakılınca kısa bir cümle gösteren eşya. Görsel romandaki büyüteçle tıklanan yerlerin 3B karşılığı.</summary>
    public class Bakilabilir : Etkilesimli
    {
        public string ipucu = "Bak"; [TextArea] public string metin;
        public override string Ipucu => ipucu;
        public override void Etkiles(OyuncuEtkilesimi o) => o.arayuz.Mesaj(metin);
    }
}
