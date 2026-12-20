using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Kareler: her yön için 2 bekleme + 4 yürüme. Sol yön, sağ karelerin aynasıdır.</summary>
    public class OyuncuAnimasyonu : MonoBehaviour
    {
        public OyuncuHareketi hareket;
        public SpriteRenderer cizici;
        public Sprite[] on, yan, arka;
        public float yurumeHizi = 8f, beklemeHizi = 1.6f;
        float sayac; bool yuruyordu; int sonKare = -1;

        void Update()
        {
            bool y = hareket.Yuruyor; if (y != yuruyordu) { sayac = 0; yuruyordu = y; }
            sayac += Time.deltaTime * (y ? yurumeHizi : beklemeHizi);
            var d = hareket.Yon; var k = d.x != 0 ? yan : d.y > 0 ? arka : on;
            cizici.sprite = k[y ? 2 + (int)sayac % 4 : (int)sayac % 2];
            cizici.flipX = d.x < 0;
            int kare = y ? (int)sayac % 4 : -1;   // 0 ve 2: ayağın yere değdiği kareler
            if (kare != sonKare && kare >= 0 && kare % 2 == 0 && hareket.GercekHiz > .8f) SesYoneticisi.Ornek.Adim();
            sonKare = kare;
        }
    }
}
