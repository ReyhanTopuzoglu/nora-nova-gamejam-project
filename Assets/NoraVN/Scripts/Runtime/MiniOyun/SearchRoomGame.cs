using NoraDili;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Koridor: oyuncu görselde tıklayarak anahtarı bulur, sonra kapıyı açar.</summary>
    public class SearchRoomGame : MinigameBase
    {
        [SerializeField] RectTransform scene; [SerializeField] Image background, patch, keyIcon, glow; [SerializeField] GameObject keySlot; [SerializeField] Button spotTemplate; [SerializeField] TMP_Text spotName; [SerializeField] AudioClip clickSound;
        [SerializeField, Tooltip("Başlık, görseli örtmesin diye birkaç saniye sonra silinir.")] CanvasGroup header; [SerializeField] float headerSeconds = 4; float headerTime;
        SearchRoomSettings s; float waited; RectTransform keySpot;
        public bool HasKey { get; private set; }
        public bool Opened { get; private set; }
        public bool HintShown { get; private set; }

        protected override void OnBegin()
        {
            spotTemplate.gameObject.SetActive(false); patch.gameObject.SetActive(false); keySlot.SetActive(false); glow.gameObject.SetActive(false); spotName.Yaz("");
            s = Settings<SearchRoomSettings>(); if (!s) { Complete(); return; }
            background.sprite = s.background; patch.sprite = s.keyTakenPatch; keyIcon.sprite = s.keyIcon; Place(patch.rectTransform, s.patchArea); feedback.Yaz(s.startMessage);
            foreach (var h in s.hotspots)
            {
                var spot = h; var b = Instantiate(spotTemplate, scene); b.name = "Nokta_" + h.name; b.gameObject.SetActive(true); Place((RectTransform)b.transform, h.area); b.onClick.AddListener(() => Click(spot));
                var hover = b.gameObject.AddComponent<HoverLabel>(); hover.Label = spotName; hover.Text = h.name;
                if (h.kind == HotspotKind.Anahtar) keySpot = (RectTransform)b.transform;
            }
            if (keySpot) { glow.rectTransform.SetParent(keySpot, false); glow.rectTransform.anchoredPosition = Vector2.zero; }
        }
        static void Place(RectTransform r, Rect a) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(a.x, -a.y); r.sizeDelta = a.size; }
        void Update()
        {
            headerTime += Time.deltaTime; header.alpha = Mathf.Clamp01(headerSeconds + 1 - headerTime);
            if (!s || HasKey || s.hintAfterSeconds <= 0 || !keySpot) return;
            if (!HintShown && (waited += Time.deltaTime) > s.hintAfterSeconds) ShowHint();
            if (HintShown) { var c = glow.color; float k = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.5f); c.a = .45f + .55f * k; glow.color = c; glow.rectTransform.localScale = Vector3.one * (1 + .08f * k); }
        }
        public void ShowHint() { if (HasKey) return; HintShown = true; feedback.Yaz(s.hintMessage); glow.gameObject.SetActive(true); }
        void Click(Hotspot h)
        {
            if (Opened) return; headerTime = Mathf.Max(headerTime, headerSeconds); GameManager.Instance.Audio.PlayEffect(clickSound);
            if (h.kind == HotspotKind.Anahtar)
            {
                if (HasKey) return; HasKey = true; patch.gameObject.SetActive(s.keyTakenPatch); keySlot.SetActive(true); glow.gameObject.SetActive(false); keySpot.gameObject.SetActive(false); spotName.Yaz(""); feedback.Yaz(h.message); GameManager.Instance.Audio.PlayVoice(h.voice);
            }
            else if (h.kind == HotspotKind.Kapi && HasKey) { Opened = true; feedback.Yaz(s.openMessage); StartCoroutine(Leave()); }
            else feedback.Yaz(h.message);
        }
        IEnumerator Leave() { yield return new WaitForSecondsRealtime(1.4f); Complete(); }
    }
}
