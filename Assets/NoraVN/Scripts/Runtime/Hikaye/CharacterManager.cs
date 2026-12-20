using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Karakterleri arka plandan bağımsız bir katmanda gösterir: konum, boy, poz, görünürlük, konuşan vurgusu.</summary>
    public class CharacterManager : MonoBehaviour
    {
        [SerializeField] RectTransform layer;
        [Header("Konumlar (ekran genişliğine oran)")]
        [SerializeField, Range(0, 1)] float left = .2f;
        [SerializeField, Range(0, 1)] float center = .5f;
        [SerializeField, Range(0, 1)] float right = .8f;
        [Header("Geçişler")]
        [SerializeField] float fadeSeconds = .45f; [SerializeField] float moveSpeed = 7;
        [SerializeField, Tooltip("Konuşmayan karakterin rengi.")] Color dimmed = new Color(.66f, .62f, .74f);

        class Actor { public RectTransform rect; public Image image; public float x, alpha; public bool leaving, speaking = true; }
        readonly Dictionary<CharacterDefinition, Actor> actors = new Dictionary<CharacterDefinition, Actor>();
        readonly List<CharacterDefinition> gone = new List<CharacterDefinition>();

        public int VisibleCount { get { int n = 0; foreach (var a in actors.Values) if (!a.leaving) n++; return n; } }
        public bool IsVisible(CharacterDefinition c) => c && actors.TryGetValue(c, out var a) && !a.leaving;

        /// <summary>Sahneyi verilen kadroya getirir; listede olmayan karakterler çıkar.</summary>
        public void SetCast(List<StageChange> cast, bool instant)
        {
            foreach (var p in actors) if (!cast.Exists(c => c.character == p.Key && !c.hide)) p.Value.leaving = true;
            Apply(cast, instant);
        }
        public void Apply(List<StageChange> changes, bool instant) { foreach (var c in changes) Apply(c); if (instant) Step(1000); }

        void Apply(StageChange c)
        {
            if (!c.character) return;
            if (c.hide) { if (actors.TryGetValue(c.character, out var old)) old.leaving = true; return; }
            var pose = c.character.Pose(c.pose); if (pose == null || !pose.sprite) { Debug.LogWarning($"[NoraVN] {c.character.name}: gösterilecek poz yok."); return; }
            var slot = c.slot == StageSlot.Varsayilan ? c.character.defaultSlot : c.slot;
            float x = slot == StageSlot.Sag ? right : slot == StageSlot.Orta ? center : left;
            if (!actors.TryGetValue(c.character, out var a))
            {
                var go = new GameObject(c.character.displayName, typeof(RectTransform), typeof(Image)); go.transform.SetParent(layer, false);
                a = actors[c.character] = new Actor { rect = (RectTransform)go.transform, image = go.GetComponent<Image>() }; a.image.raycastTarget = false; a.image.color = new Color(1, 1, 1, 0);
            }
            a.leaving = false; a.image.sprite = pose.sprite; a.x = x;
            float h = c.character.stageHeight * (pose.scale <= 0 ? 1 : pose.scale) * (c.scale <= 0 ? 1 : c.scale); var r = pose.sprite.rect;
            a.rect.sizeDelta = new Vector2(h * r.width / r.height, h); a.rect.pivot = new Vector2(.5f, 0);
            a.rect.localScale = new Vector3(c.flip ? -1 : 1, 1, 1); a.rect.anchoredPosition = new Vector2(c.offset.x, c.character.stageBottom + c.offset.y);
            if (a.alpha <= 0) a.rect.anchorMin = a.rect.anchorMax = new Vector2(x, 0);
        }
        /// <summary>Konuşan karakter öne çıkar, diğerleri hafif koyulaşır. Anlatıcıda (null) herkes aynı kalır.</summary>
        public void Highlight(CharacterDefinition speaker)
        {
            bool any = IsVisible(speaker);
            foreach (var p in actors) { p.Value.speaking = !any || p.Key == speaker; if (any && p.Key == speaker) p.Value.rect.SetAsLastSibling(); }
        }
        void Update() => Step(Time.unscaledDeltaTime);
        void Step(float dt)
        {
            gone.Clear();
            foreach (var p in actors)
            {
                var a = p.Value; a.alpha = Mathf.MoveTowards(a.alpha, a.leaving ? 0 : 1, dt / Mathf.Max(.05f, fadeSeconds));
                float x = Mathf.Lerp(a.rect.anchorMin.x, a.x, 1 - Mathf.Exp(-moveSpeed * dt)); a.rect.anchorMin = a.rect.anchorMax = new Vector2(x, 0);
                var tint = Color.Lerp(a.image.color, a.speaking ? Color.white : dimmed, 1 - Mathf.Exp(-9 * dt)); tint.a = a.alpha; a.image.color = tint;
                if (a.leaving && a.alpha <= 0) gone.Add(p.Key);
            }
            foreach (var c in gone) { Destroy(actors[c].rect.gameObject); actors.Remove(c); }
        }
    }
}
