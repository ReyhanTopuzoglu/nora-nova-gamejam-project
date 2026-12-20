using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Arka planı ekranı kaplayacak şekilde gösterir ve yumuşak geçişle değiştirir. İnceleme modunda yakınlaşıp kaydırılabilir.</summary>
    public class BackgroundManager : MonoBehaviour
    {
        [SerializeField] Image back, front; [SerializeField] RectTransform frame; [SerializeField] float fadeSeconds = 1.1f;
        public BackgroundDefinition Current { get; private set; }
        public bool IsFading => front.color.a < 1;
        float zoom = 1, targetZoom = 1; Vector2 pan, targetPan;

        public void Show(BackgroundDefinition bg, bool instant)
        {
            if (!bg || bg == Current) return;
            back.sprite = front.sprite; back.color = front.sprite && Current ? Color.white : Color.black;
            Current = bg; front.sprite = bg.sprite; front.color = new Color(1, 1, 1, instant ? 1 : 0);
            Fit(back); Fit(front);
        }
        static void Fit(Image i)
        {
            if (i.sprite && i.TryGetComponent(out AspectRatioFitter f)) f.aspectRatio = i.sprite.rect.width / i.sprite.rect.height;
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (front.color.a < 1) front.color = new Color(1, 1, 1, Mathf.MoveTowards(front.color.a, 1, dt / Mathf.Max(.05f, fadeSeconds)));
            float k = 1 - Mathf.Exp(-10 * dt); zoom = Mathf.Lerp(zoom, targetZoom, k); pan = Vector2.Lerp(pan, targetPan, k);
            frame.localScale = new Vector3(zoom, zoom, 1); frame.anchoredPosition = pan;
        }
        public float Zoom => targetZoom;
        public void ZoomBy(float amount) { targetZoom = Mathf.Clamp(targetZoom + amount, 1, 2.5f); Clamp(); }
        public void PanBy(Vector2 delta) { targetPan += delta; Clamp(); }
        public void ResetView() { targetZoom = 1; targetPan = Vector2.zero; }
        void Clamp()   // görselin kenarı ekranın içine girmesin
        {
            Vector2 m = frame.rect.size * (targetZoom - 1) * .5f;
            targetPan = new Vector2(Mathf.Clamp(targetPan.x, -m.x, m.x), Mathf.Clamp(targetPan.y, -m.y, m.y));
        }
    }
}
