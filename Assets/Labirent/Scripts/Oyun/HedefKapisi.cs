using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Evin önündeki bitiş tetikleyicisi.</summary>
    public class HedefKapisi : MonoBehaviour
    {
        public Transform kapiOnu;
        void OnTriggerEnter2D(Collider2D c) { if (c.GetComponentInParent<OyuncuHareketi>()) OyunYoneticisi.Ornek.HedefeUlasildi(this); }
    }
}
