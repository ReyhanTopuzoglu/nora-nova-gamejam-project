using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Oyuncu bölgeye ilk girdiğinde bir kez görünen anlatım cümlesi.</summary>
    [RequireComponent(typeof(Collider))]
    public class BolgeYazisi : MonoBehaviour
    {
        public OyuncuEtkilesimi oyuncu; [TextArea] public string metin; public float sure = 5f;
        public bool Gosterildi { get; private set; }
        void OnTriggerEnter(Collider c) { if (Gosterildi || c.transform != oyuncu.transform) return; Gosterildi = true; oyuncu.arayuz.Mesaj(metin, sure); }
    }
}
