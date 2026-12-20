using Nora.YananEv;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nora.TerkEv
{
    /// <summary>Bakılan ve yeterince yakın olan etkileşimli nesneyi bulur, göstergeyi açar, E ile kullanır. İnceleme sırasında oyuncu kontrolünü durdurur.</summary>
    public class OyuncuEtkilesimi : MonoBehaviour
    {
        public OyuncuKontrol oyuncu; public OyuncuKamera salinim; public Camera kamera; public Envanter envanter; public EtkilesimArayuzu arayuz;
        [Tooltip("Gözden nesneye en fazla uzaklık (m)")] public float menzil = 2f;
        [Tooltip("Küçük nesnelere nişan almayı kolaylaştıran pay (m)")] public float nisanPayi = 0.07f;

        public Etkilesimli Bakilan { get; private set; }
        /// <summary>Yürüme ve bakış durduruldu (inceleme ya da sahne geçişi).</summary>
        public bool KontrolKapali { get; private set; }

        static readonly RaycastHit[] isabet = new RaycastHit[24];

        void Update()
        {
            Bakilan = KontrolKapali || oyuncu.ImlecSerbest ? null : Bul();
            arayuz.Gosterge(Bakilan ? Bakilan.Ipucu : null);
            if (Bakilan && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Bakilan.Etkiles(this);
        }

        Etkilesimli Bul() { var i = new Ray(kamera.transform.position, kamera.transform.forward); var e = Ilk(i, 0f); return e ? e : Ilk(i, nisanPayi); }
        Etkilesimli Ilk(Ray isin, float yaricap)
        {
            int n = yaricap > 0f ? Physics.SphereCastNonAlloc(isin, yaricap, isabet, menzil, ~0, QueryTriggerInteraction.Collide) : Physics.RaycastNonAlloc(isin, isabet, menzil, ~0, QueryTriggerInteraction.Collide);
            Etkilesimli iyi = null; float en = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                var c = isabet[k].collider; if (isabet[k].distance >= en || c.transform.IsChildOf(oyuncu.transform)) continue;
                var e = c.GetComponentInParent<Etkilesimli>(); if (e && !e.Etkin) e = null;
                if (!e && c.isTrigger) continue;             // bölge tetikleyicileri görüşü kesmez
                en = isabet[k].distance; iyi = e;            // önde duvar varsa arkasındaki nesne kullanılamaz
            }
            return iyi;
        }

        public void KontroluKapat()
        {
            if (KontrolKapali) return; KontrolKapali = true;
            oyuncu.enabled = false; salinim.enabled = false;                           // OyuncuKontrol kapanırken imleci bırakır: burada gizli kalsın
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        public void KontroluAc() { if (!KontrolKapali) return; KontrolKapali = false; oyuncu.enabled = true; salinim.enabled = true; }
    }
}
