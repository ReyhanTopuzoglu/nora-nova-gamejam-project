using UnityEngine;

namespace LetheGolu
{
    /// <summary>Sağ üstteki geçidin basamağındaki tetik. Nora değince sahne biter.</summary>
    public class HedefGecidi : MonoBehaviour
    {
        public Durak gecitOnu;
        void OnTriggerEnter2D(Collider2D c) { if (c.GetComponentInParent<NoraHareketi>()) LetheYoneticisi.Ornek.HedefeUlasildi(this); }
    }
}
