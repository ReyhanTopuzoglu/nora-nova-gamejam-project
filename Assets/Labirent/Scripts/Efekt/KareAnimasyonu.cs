using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Su gibi basit döngüler ve hafif yüzme hareketi.</summary>
    public class KareAnimasyonu : MonoBehaviour
    {
        public Sprite[] kareler; public float hiz = 2.5f; [Tooltip("Piksel olarak yukarı aşağı salınım")] public float yuzme;
        SpriteRenderer r; Vector3 ilk; float faz;
        void Awake() { r = GetComponent<SpriteRenderer>(); ilk = transform.localPosition; faz = transform.position.x * 1.7f; }
        void Update()
        {
            if (kareler != null && kareler.Length > 0) r.sprite = kareler[(int)(Time.time * hiz + faz) % kareler.Length];
            if (yuzme > 0) transform.localPosition = ilk + Vector3.up * (Mathf.Round(Mathf.Sin(Time.time * 1.6f + faz) * yuzme) / 16f);
        }
    }
}
