using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LumiLabirent
{
    /// <summary>Fener ışığının hafif titremesi.</summary>
    public class FenerIsigi : MonoBehaviour
    {
        public float temel = 1f, oynama = .08f; Light2D isik; float faz;
        void Awake() { isik = GetComponent<Light2D>(); faz = Mathf.Abs(transform.position.x * 3.1f + transform.position.y * 7.7f); }
        void Update() => isik.intensity = temel + (Mathf.PerlinNoise(faz, Time.time * 1.8f) - .5f) * 2 * oynama;
    }
}
