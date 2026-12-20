using Nora.YananEv;
using UnityEngine;

namespace Nora.Mezarlik
{
    /// <summary>Adım seslerini basılan yere göre seçer: taş yol ya da çim.</summary>
    public class ZeminAdimi : MonoBehaviour
    {
        public AdimSesleri adim; public AudioClip[] tas, cim; [Tooltip("Yolun orta çizgisi")] public Vector3[] yol; public float yariEn = 1.2f;
        public bool Yolda { get; private set; }
        void Update() { Yolda = Uzaklik(transform.position) < yariEn; adim.adimlar = Yolda ? tas : cim; }
        public float Uzaklik(Vector3 p)
        {
            float en = float.MaxValue; p.y = 0f;
            for (int i = 1; i < yol.Length; i++) { Vector3 a = yol[i - 1], d = yol[i] - a; a.y = d.y = 0f; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude); en = Mathf.Min(en, (a + d * t - p).sqrMagnitude); }
            return Mathf.Sqrt(en);
        }
    }
}
