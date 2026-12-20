using NoraDili;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Büyüteç modu: tekerlekle yakınlaşma, sürükleyerek gezinme, işaretli nesneye tıklayınca kısa metin. Sesi olan nesneler imleç yaklaştıkça duyulur.</summary>
    public class InspectView : MonoBehaviour, IScrollHandler, IDragHandler, IPointerClickHandler
    {
        [SerializeField] BackgroundManager backgrounds; [SerializeField] Canvas canvas; [SerializeField] StoryManager story;
        [SerializeField, Tooltip("Nesne yerleri bu görselin içine göre hesaplanır.")] RectTransform picture; [SerializeField] Image markerTemplate;
        [SerializeField] GameObject panel; [SerializeField] TMP_Text title, body;
        [SerializeField, Tooltip("Ses, nesnenin kenarından bu kadar piksel uzakta tamamen susar.")] float hearingDistance = 320;
        readonly List<Image> markers = new List<Image>(); readonly List<AudioSource> voices = new List<AudioSource>(); List<InspectSpot> spots = new List<InspectSpot>();

        readonly HashSet<InspectSpot> heard = new HashSet<InspectSpot>();   // bir kez duyulan sesler

        public InspectSpot Selected { get; private set; }
        public int MarkerCount => markers.Count;
        /// <summary>Testler için: doluysa fare yerine bu nokta kullanılır (1920x1080, sol üstten).</summary>
        public Vector2? PointerOverride { get; set; }
        Camera Cam => canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        void OnEnable()
        {
            Select(null); if (!story || !story.Node) return; spots = story.Node.inspectSpots.FindAll(s => !s.hidden);
            foreach (var s in spots)
            {
                var m = Instantiate(markerTemplate, picture); m.name = "Isaret_" + s.name; m.gameObject.SetActive(true); m.raycastTarget = false; markers.Add(m);
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = new Vector2(s.area.center.x / 1920, 1 - s.area.center.y / 1080); m.rectTransform.anchoredPosition = Vector2.zero;
                AudioSource a = null; if (s.sound) { a = gameObject.AddComponent<AudioSource>(); a.clip = s.sound; a.loop = !s.once; a.volume = 0; a.spatialBlend = 0; if (!s.once) a.Play(); } voices.Add(a);
            }
        }
        void OnDisable()
        {
            foreach (var m in markers) if (m) Destroy(m.gameObject); foreach (var a in voices) if (a) Destroy(a);
            markers.Clear(); voices.Clear(); spots = new List<InspectSpot>(); PointerOverride = null;
        }
        public void OnScroll(PointerEventData e) => backgrounds.ZoomBy(Mathf.Sign(e.scrollDelta.y) * .2f);
        public void OnDrag(PointerEventData e) => backgrounds.PanBy(e.delta / canvas.scaleFactor);
        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging) return; var p = ToPicture(e.position); InspectSpot best = null;
            foreach (var s in spots) if (s.area.Contains(p) && (best == null || s.area.width * s.area.height < best.area.width * best.area.height)) best = s;
            Select(best);
        }
        void Select(InspectSpot s) { Selected = s; panel.SetActive(s != null); if (s != null) { title.Yaz(s.name); body.Yaz(s.text); } }
        Vector2 ToPicture(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(picture, screen, Cam, out var l); var r = picture.rect;
            return new Vector2((l.x - r.xMin) / r.width * 1920, (r.yMax - l.y) / r.height * 1080);
        }
        /// <summary>İmleç nesnenin üstündeyken 1, uzaklaştıkça 0.</summary>
        public float Closeness(InspectSpot s, Vector2 p)
        {
            float dx = Mathf.Max(s.area.xMin - p.x, 0, p.x - s.area.xMax), dy = Mathf.Max(s.area.yMin - p.y, 0, p.y - s.area.yMax); float k = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) / hearingDistance); return k * k;
        }
        public bool IsPlaying(string spot) { int i = spots.FindIndex(s => s.name == spot); return i >= 0 && voices[i] && voices[i].isPlaying; }
        public float VolumeOf(string spot) { int i = spots.FindIndex(s => s.name == spot); return i < 0 || !voices[i] ? 0 : voices[i].volume; }
        void Update()
        {
            var mouse = Pointer.current; Vector2 p = PointerOverride ?? (mouse != null ? ToPicture(mouse.position.ReadValue()) : new Vector2(-9999, -9999)); float effects = GameManager.Instance.Save.Settings.effects, near = Mathf.Lerp(.6f, 1, (backgrounds.Zoom - 1) / 1.5f);
            for (int i = 0; i < spots.Count; i++)
            {
                markers[i].rectTransform.localScale = Vector3.one * (spots[i] == Selected ? 1.25f : 1 + .07f * Mathf.Sin(Time.unscaledTime * 2.4f + i)) / backgrounds.Zoom;
                if (voices[i] && spots[i].once && Closeness(spots[i], p) > .3f && heard.Add(spots[i])) voices[i].Play();
                if (voices[i]) voices[i].volume = Mathf.MoveTowards(voices[i].volume, Closeness(spots[i], p) * effects * near, Time.unscaledDeltaTime * 1.5f);
            }
        }
    }
}
