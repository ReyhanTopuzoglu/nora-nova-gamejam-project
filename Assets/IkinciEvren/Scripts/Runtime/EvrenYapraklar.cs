using System;
using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Köpük yapraklar: her parça küçük olarak belirir, süzülür ve daldaki kendi yerine yerleşir.</summary>
    public class EvrenYapraklar : EvrenOge
    {
        [Serializable] public class Parca { public SpriteRenderer sprite; public Vector3 home; [Range(0, 1)] public float order; public Vector2 from; public float phase; public bool bubble; }
        public Parca[] pieces = new Parca[0];
        [Tooltip("Tek bir parçanın yerleşme süresi (bütün yaprak süresine oranı)."), Range(0.1f, 0.8f)] public float pieceDuration = 0.42f;
        [Tooltip("Parçanın uçarak geldiği mesafe çarpanı.")] public float travel = 1f;
        [Range(0, 1)] public float startScale = 0.25f;
        [Tooltip("Yerleştikten sonraki hafif salınım (birim). 0: tamamen sabit.")] public float idle = 0.012f;

        public override void Evaluate(float t, EvrenSekans seq)
        {
            float p = Progress(t);
            foreach (var q in pieces)
            {
                if (!q.sprite) continue;
                float u = Mathf.Clamp01((p - q.order * (1f - pieceDuration)) / pieceDuration);
                q.sprite.enabled = u > 0.001f;
                if (!q.sprite.enabled) continue;
                float e = 1f - Mathf.Pow(1f - u, 3f);
                float s = Mathf.Lerp(startScale, 1f, e);
                float away = (1f - e) * travel;
                var curl = new Vector2(Mathf.Sin(u * 4f + q.phase), Mathf.Cos(u * 3f + q.phase)) * 0.12f * away;
                float k = idle * e * (q.bubble ? 1f : 0.35f);
                var sway = new Vector2(Mathf.Sin(t * 0.9f + q.phase), Mathf.Sin(t * 0.7f + q.phase * 1.7f)) * k;
                var off = q.from * away + curl + sway;
                q.sprite.transform.localPosition = q.home + new Vector3(off.x, off.y, 0f);
                q.sprite.transform.localScale = new Vector3(s, s, 1f);
                q.sprite.color = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, u * 1.8f));
            }
        }
    }
}
