using UnityEngine;

namespace Nora.Letter
{
    /// <summary>
    /// Mum mührün kırılması: önce içten ışık sızan çatlaklar belirir ve mühür titrer, ardından mühür
    /// parçalara ayrılıp dönerek dağılır ve kaybolur. Erime/akma yoktur; parçalar katı kalır.
    /// </summary>
    public class WaxSealBreak : LetterStep
    {
        [Tooltip("Titreşimin uygulandığı kök (parçalar ve çatlaklar bunun altında).")]
        public Transform shakeRoot;
        public SpriteRenderer wholeSeal;
        public SpriteRenderer cracks;
        public SpriteRenderer[] shards = new SpriteRenderer[0];
        [Tooltip("Kırılma anındaki kısa ışık patlaması (isteğe bağlı).")]
        public SpriteRenderer flash;
        public Collider2D clickArea;

        [Header("Zamanlama (saniye)")]
        public float crackEnd = 0.6f;
        public float separateAt = 0.6f;
        public float shardLife = 1.35f;

        [Header("Hareket")]
        public float shakeAmplitude = 0.014f;
        public Vector2 shardDistance = new Vector2(0.35f, 0.75f);
        public float gravity = 1.6f;
        public float maxSpin = 70f;
        public int seed = 7;

        Vector3[] shardHome;

        void Reset() { duration = 2.1f; }

        void CacheHomes()
        {
            if (shardHome != null && shardHome.Length == shards.Length) return;
            shardHome = new Vector3[shards.Length];
            for (int i = 0; i < shards.Length; i++) shardHome[i] = shards[i] ? shards[i].transform.localPosition : Vector3.zero;
        }

        public override void Evaluate(float t)
        {
            CacheHomes();
            bool started = t >= 0f;
            float tc = Mathf.Max(0f, t);

            // 1) Çatlaklar ve titreme
            float crackK = started ? LetterEase.Smooth(0.05f, crackEnd, tc) : 0f;
            float crackFade = started ? 1f - LetterEase.Smooth(separateAt + 0.05f, separateAt + 0.45f, tc) : 1f;
            if (cracks)
            {
                float flicker = 0.85f + 0.15f * Mathf.Sin(tc * 47f);
                var c = cracks.color; c.a = crackK * crackFade * flicker; cracks.color = c;
            }
            if (shakeRoot)
            {
                float amp = started && tc < separateAt ? shakeAmplitude * LetterEase.Smooth(0.1f, separateAt, tc) : 0f;
                float n = Mathf.Floor(tc * 42f);
                shakeRoot.localPosition = new Vector3((LetterEase.Hash(seed, (int)n, 1) - 0.5f) * 2f * amp,
                                                      (LetterEase.Hash(seed, (int)n, 2) - 0.5f) * 2f * amp, 0f);
            }

            // 2) Bütün mühür → parçalar
            bool separated = started && tc >= separateAt;
            if (wholeSeal) wholeSeal.enabled = !separated;
            if (flash)
            {
                float f = started ? LetterEase.Smooth(separateAt - 0.12f, separateAt, tc) * (1f - LetterEase.Smooth(separateAt, separateAt + 0.5f, tc)) : 0f;
                var c = flash.color; c.a = 0.55f * f; flash.color = c;
                float s = 1.6f + 1.4f * LetterEase.Smooth(separateAt - 0.12f, separateAt + 0.5f, tc);
                flash.transform.localScale = new Vector3(s, s, 1f);
            }
            for (int i = 0; i < shards.Length; i++)
            {
                var sr = shards[i]; if (!sr) continue;
                sr.enabled = separated;
                Vector3 home = shardHome[i];
                float delay = LetterEase.Hash(seed, i, 3) * 0.12f;
                float a = separated ? LetterEase.Clamp01((tc - separateAt - delay) / shardLife) : 0f;
                Vector2 dir = ((Vector2)home).sqrMagnitude > 1e-4f ? ((Vector2)home).normalized
                    : new Vector2(LetterEase.Hash(seed, i, 4) - 0.5f, LetterEase.Hash(seed, i, 5) - 0.5f).normalized;
                float dist = Mathf.Lerp(shardDistance.x, shardDistance.y, LetterEase.Hash(seed, i, 6));
                float tt = a * shardLife;
                Vector3 off = (Vector3)(dir * dist * LetterEase.OutCubic(a)) + Vector3.down * (0.5f * gravity * tt * tt * 0.35f);
                sr.transform.localPosition = home + off;
                float spin = (LetterEase.Hash(seed, i, 7) - 0.5f) * 2f * maxSpin;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, spin * LetterEase.OutCubic(a));
                float sc = 1f - 0.18f * a;
                sr.transform.localScale = new Vector3(sc, sc, 1f);
                var c = sr.color; c.a = 1f - LetterEase.Smooth(0.35f, 1f, a); sr.color = c;
            }
            if (clickArea) clickArea.enabled = !started;
        }
    }
}
