using System;
using UnityEngine;

namespace IkinciEvren
{
    /// <summary>Rüzgâr, mistik atmosfer ve çeşme suyu: her biri ayrı AudioSource. Klipler Inspector'dan değiştirilebilir; seviyeler aşamaları izler.</summary>
    public class EvrenSes : MonoBehaviour
    {
        [Serializable] public class Kanal
        {
            public string name; public AudioSource source;
            [Tooltip("Sesin girmeye başladığı aşama.")] public EvrenAsama stage;
            [Tooltip("Aşamanın neresinde başlar."), Range(0, 1)] public float at;
            public float fadeIn = 2f;
            [Range(0, 1)] public float volume = 0.4f;
        }
        public Kanal[] channels = new Kanal[0];
        [Range(0, 1)] public float master = 0.8f;
        [Tooltip("Sekans sonunda bu kadar saniyede hafifçe kısılır.")] public float endFade = 1.2f;
        [Range(0, 1), Tooltip("Sekans bittikten sonra kalan seviye.")] public float levelAfterEnd = 0f;

        public float Level(Kanal c, float t, EvrenSekans seq)
        {
            float s = c.stage ? c.stage.start + c.stage.duration * c.at : 0f;
            float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - s) / Mathf.Max(0.01f, c.fadeIn)));
            float e = Mathf.Lerp(levelAfterEnd, 1f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((seq.Length - t) / Mathf.Max(0.01f, endFade))));
            return a * e * c.volume * master;
        }
        public void Evaluate(float t, EvrenSekans seq, bool playing)
        {
            foreach (var c in channels)
            {
                if (!c.source) continue;
                c.source.volume = Level(c, t, seq);
                if (playing && c.source.clip && !c.source.isPlaying) c.source.Play();
                if (!playing && c.source.isPlaying) c.source.Pause();
            }
        }
    }
}
