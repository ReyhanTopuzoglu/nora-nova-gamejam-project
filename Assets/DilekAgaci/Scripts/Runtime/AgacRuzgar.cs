using UnityEngine;

namespace DilekAgaci
{
    /// <summary>Sahnenin ortak esintisi. Hesaplar Shaders/AgacOrtak.hlsl ile aynıdır; piksel uzayı 1671x941, y aşağı.</summary>
    public class AgacRuzgar : MonoBehaviour
    {
        public const float W = 1671f, H = 941f, PPU = 100f;
        [Tooltip("Esintinin zamana göre gücü (yatay: saniye). 0,5 sakin, 1 belirgin esinti.")]
        public AnimationCurve guc = new AnimationCurve(new Keyframe(0, .5f), new Keyframe(2.6f, .55f), new Keyframe(4.6f, 1.15f), new Keyframe(7f, .95f), new Keyframe(11f, .65f));
        [Range(0, 2), Tooltip("Bütün esintinin çarpanı.")] public float genelGuc = 1f;
        [Range(0.2f, 2), Tooltip("Salınımların hızı.")] public float hiz = 1f;
        [Range(0, 2), Tooltip("Ağaç dallarının salınım miktarı.")] public float dalMiktari = 1f;
        public float Saat { get; private set; }
        public float Guc { get; private set; }
        static readonly int S = Shader.PropertyToID("_AgacSaat"), G = Shader.PropertyToID("_AgacGuc"), D = Shader.PropertyToID("_AgacDal");

        public void Evaluate(float t) => Evaluate(t, t);
        /// <summary>saat: salınımların zamanı. Ana kurdele bekletilirken de ilerler, esintinin gücü ise t'de kalır.</summary>
        public void Evaluate(float t, float saat)
        {
            Saat = saat * hiz; Guc = guc.Evaluate(t) * genelGuc;
            Shader.SetGlobalFloat(S, Saat); Shader.SetGlobalFloat(G, Guc); Shader.SetGlobalFloat(D, dalMiktari);
        }

        /// <summary>Ağaç dallarının p noktasındaki kayması (piksel).</summary>
        public Vector2 Dal(Vector2 p)
        {
            float w = Mathf.Clamp01((560 - p.y) / 380); w = w * w * (3 - 2 * w) * (.35f + .65f * Mathf.Clamp01(Mathf.Abs(p.x - 820) / 380));
            float f = p.x * .006f + p.y * .003f;
            float x = Mathf.Sin(Saat * 1.05f - f) * .7f + Mathf.Sin(Saat * 1.73f - f * 1.9f + 1.3f) * .3f, y = Mathf.Sin(Saat * 1.3f - f * 1.6f + .7f);
            return new Vector2(x * 4.5f + Guc * 2f, y * 2.2f) * (w * Guc * dalMiktari);
        }

        /// <summary>Sol üst köşedeki sarkan dalın kayması (piksel).</summary>
        public Vector2 Kose(Vector2 p)
        {
            float w = Mathf.Clamp01((p.x + p.y * .6f) / 420);
            return new Vector2(Mathf.Sin(Saat * .9f - p.y * .008f) * 3.5f, Mathf.Sin(Saat * 1.1f - p.x * .007f) * 2.2f) * (w * Guc * dalMiktari);
        }

        public static Vector3 Dunya(Vector2 px, float z = 0) => new Vector3((px.x - W * .5f) / PPU, (H * .5f - px.y) / PPU, z);
    }
}
