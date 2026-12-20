using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Karttaki görseli pırıltılar arasında bir başka görsele dönüştürür (cin Nora'ya pelerini giydirirken). Satır değişince kendini temizler.</summary>
    public class CardReveal : MonoBehaviour
    {
        const float Wait = .5f, Change = 1.1f, Sparkling = 2.6f; const int Count = 46;
        class Sparkle { public Image image; public float born, life, size, spin; public Vector2 from, drift; }
        readonly List<Sparkle> sparkles = new List<Sparkle>(); Image card, old; float clock;
        public float Progress => Mathf.Clamp01((clock - Wait) / Change);

        public void Begin(Image target, Sprite before, Sprite sparkle)
        {
            card = target; card.color = new Color(1, 1, 1, 0); old = Child("Once", before); old.rectTransform.anchorMin = Vector2.zero; old.rectTransform.anchorMax = Vector2.one; old.rectTransform.offsetMin = old.rectTransform.offsetMax = Vector2.zero; old.preserveAspect = true;
            if (!sparkle) return;
            for (int i = 0; i < Count; i++)
            {   // pırıltılar ayaktan omza doğru sarmal çizer
                float u = i / (Count - 1f), a = u * 19; var s = new Sparkle { image = Child("Parilti", sparkle), born = .15f + u * 1.5f, life = Random.Range(.6f, 1.1f), size = Random.Range(26f, 74f), spin = Random.Range(-90f, 90f), from = new Vector2(Mathf.Cos(a) * Random.Range(70f, 150f), Mathf.Lerp(-190, 170, u) + Random.Range(-25f, 25f)), drift = new Vector2(Random.Range(-30f, 30f), Random.Range(20f, 80f)) };
                s.image.color = Color.clear; sparkles.Add(s);
            }
        }
        Image Child(string n, Sprite s) { var i = new GameObject(n, typeof(RectTransform)).AddComponent<Image>(); i.transform.SetParent(card.transform, false); i.sprite = s; i.raycastTarget = false; return i; }
        void Update()
        {
            clock += Time.unscaledDeltaTime; float p = Mathf.SmoothStep(0, 1, Progress); card.color = new Color(1, 1, 1, p); old.color = new Color(1, 1, 1, 1 - p * p);
            foreach (var s in sparkles)
            {
                float t = (clock - s.born) / s.life; if (t <= 0 || t >= 1) { s.image.color = Color.clear; continue; }
                var r = s.image.rectTransform; r.sizeDelta = Vector2.one * s.size * Mathf.Sin(t * Mathf.PI); r.anchoredPosition = s.from + s.drift * t; r.localEulerAngles = new Vector3(0, 0, s.spin * t); s.image.color = new Color(1, .86f, .55f, Mathf.Sin(t * Mathf.PI));
            }
            if (clock > Sparkling + .5f) Destroy(this);
        }
        void OnDestroy() { if (card) card.color = Color.white; if (old) Destroy(old.gameObject); foreach (var s in sparkles) if (s.image) Destroy(s.image.gameObject); }
    }
}
