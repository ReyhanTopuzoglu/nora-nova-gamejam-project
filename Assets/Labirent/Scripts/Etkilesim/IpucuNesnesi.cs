using UnityEngine;

namespace LumiLabirent
{
    /// <summary>İncelenince kısa bir metin gösteren kitap, heykel vb.</summary>
    public class IpucuNesnesi : Etkilesimli
    {
        [TextArea(2, 4)] public string metin;
        [Tooltip("Haritada kırmızı görünür")] public bool gorev;
        public bool Incelendi { get; private set; }
        public override void Etkiles()
        {
            if (!Incelendi) { EfektYoneticisi.Ornek.Parilti(IsaretNoktasi - Vector2.up * .8f, 6, .7f); SesYoneticisi.Ornek.Onay(); }
            Incelendi = true; ArayuzYoneticisi.Ornek.MesajGoster(metin);
        }
        public override void Uzaklasildi() => ArayuzYoneticisi.Ornek.MesajKapat();
    }
}
