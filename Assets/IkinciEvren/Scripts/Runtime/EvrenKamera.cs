using System;
using UnityEngine;

namespace IkinciEvren
{
    /// <summary>
    /// Perspektif kamera: katmanlar farklı derinlikte durduğu için kamera kaydıkça gerçek parallax oluşur.
    /// Duraklar aşamalara bağlıdır; aşama süresi değişince kamera da uyum sağlar. Son durak görselin tamamıdır.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class EvrenKamera : MonoBehaviour
    {
        [Serializable] public class Durak
        {
            public string name; public EvrenAsama stage;
            [Range(0, 1), Tooltip("Aşamanın neresinde bu kadraja varılır.")] public float at;
            [Tooltip("Kadrajın görseldeki merkezi (piksel, 1670x942).")] public Vector2 centerPx;
            [Tooltip("Kadraja giren görsel genişliği (piksel). 1670 = tamamı.")] public float widthPx;
            public float Time => stage ? stage.start + stage.duration * at : 0f;
        }
        public Durak[] stops = new Durak[0];
        public const float W = 1670f, H = 942f, PPU = 100f, Distance = 18f, VisibleHeight = W / (16f / 9f) / PPU;
        public static float Fov => 2f * Mathf.Atan(VisibleHeight * 0.5f / Distance) * Mathf.Rad2Deg;

        [Tooltip("Duraklar arası geçişin yumuşatma payı (saniye). Büyüdükçe hareket daha akışkan olur; kamera duraklarda hiç durmaz.")] public float smoothing = 1.6f;

        Vector3 Path(float t)
        {
            int n = stops.Length; if (t <= stops[0].Time) return Val(0);
            for (int i = 0; i < n - 1; i++) if (t < stops[i + 1].Time) return Vector3.Lerp(Val(i), Val(i + 1), (t - stops[i].Time) / Mathf.Max(0.01f, stops[i + 1].Time - stops[i].Time));
            return Val(n - 1);
        }

        public void Evaluate(float t)
        {
            if (stops.Length == 0) return;
            // yolun çevresindeki ağırlıklı ortalama: hız hiçbir yerde sıçramaz, hareket tek parça akar
            const int K = 48; Vector3 v = Vector3.zero; float sum = 0;
            for (int k = -K; k <= K; k++) { float u = k / (float)(K + 1), g = (1 - u * u) * (1 - u * u); v += Path(t + u * smoothing) * g; sum += g; }
            v /= sum;
            float w = Mathf.Min(Mathf.Exp(v.z), W), hw = w * 0.5f, hh = w * 9f / 32f;
            float x = Mathf.Clamp(v.x, hw, W - hw), y = Mathf.Clamp(v.y, hh, H - hh);
            GetComponent<Camera>().fieldOfView = Fov;
            transform.position = new Vector3((x - W * 0.5f) / PPU, (H * 0.5f - y) / PPU, -Distance * w / W);
        }
        Vector3 Val(int i) => new Vector3(stops[i].centerPx.x, stops[i].centerPx.y, Mathf.Log(stops[i].widthPx));
    }
}
