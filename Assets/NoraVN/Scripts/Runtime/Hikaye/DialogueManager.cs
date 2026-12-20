using NoraDili;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Diyalog kutusu: harf harf yazar; ilk tık yazıyı tamamlar, ikinci tık sonraki satıra geçer.</summary>
    public class DialogueManager : MonoBehaviour
    {
        [SerializeField] CanvasGroup box; [SerializeField] TMP_Text body, nameText; [SerializeField] GameObject namePlate, portraitFrame;
        [SerializeField] Image portrait, arrow; [SerializeField] ClickArea clickArea; [SerializeField] RectTransform bodyRect;
        [SerializeField] GameObject cardRoot; [SerializeField] Image card;
        [SerializeField, Tooltip("Portre varken metnin sol boşluğu.")] float insetWithPortrait = 270; [SerializeField] float insetNarrator = 90;
        [SerializeField] Color speakerColor = Color.white, narratorColor = new Color(.88f, .82f, .93f);

        public event Action Advanced;
        public bool Paused { get; set; }
        public bool IsTyping { get; private set; }
        public bool IsOpen { get; private set; }
        public string FullText => body.text;
        public int VisibleCharacters => body.maxVisibleCharacters;
        float shown; int total; CardReveal reveal;

        void Awake() { clickArea.Clicked += Advance; Dil.Degisti += OnLanguage; Hide(); box.alpha = 0; }

        public void Show(StoryLine line)
        {
            var s = line.speaker; bool narrator = !s; IsOpen = true;
            namePlate.SetActive(!narrator); if (s) { nameText.Yaz(s.displayName); nameText.color = s.nameColor; }
            var p = s ? s.Portrait(line.expression) : null; portraitFrame.SetActive(p); portrait.sprite = p;
            bodyRect.offsetMin = new Vector2(p ? insetWithPortrait : insetNarrator, bodyRect.offsetMin.y);
            body.color = narrator ? narratorColor : speakerColor; body.alignment = narrator ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            cardRoot.SetActive(line.card); card.sprite = line.card;
            if (reveal) Destroy(reveal); if (line.card && line.cardFrom) { reveal = card.gameObject.AddComponent<CardReveal>(); reveal.Begin(card, line.cardFrom, line.cardSparkle); }
            body.Yaz(line.text); body.maxVisibleCharacters = 0; Measure();
            shown = 0; IsTyping = total > 0; arrow.enabled = !IsTyping;
        }
        void Measure() { body.ForceMeshUpdate(); total = body.textInfo.characterCount; }
        /// <summary>Dil değişince yazı alanı yenilenmiştir; harf sayısı yeniden ölçülür.</summary>
        void OnLanguage() { if (IsOpen) Measure(); }
        void OnDestroy() => Dil.Degisti -= OnLanguage;
        public void Hide() { IsOpen = IsTyping = false; cardRoot.SetActive(false); }

        public void Advance()
        {
            if (Paused || !IsOpen) return;
            if (IsTyping) { Finish(); return; }
            Advanced?.Invoke();
        }
        void Finish() { IsTyping = false; body.maxVisibleCharacters = int.MaxValue; arrow.enabled = true; }

        void Update()
        {
            box.alpha = Mathf.MoveTowards(box.alpha, IsOpen ? 1 : 0, Time.unscaledDeltaTime * 5);
            if (Paused || !IsOpen) return;
            if (IsTyping)
            {
                shown += Time.unscaledDeltaTime * GameManager.Instance.Save.Settings.charsPerSecond;
                body.maxVisibleCharacters = Mathf.Min(total, (int)shown); if (shown >= total) Finish();
            }
            else arrow.rectTransform.anchoredPosition = new Vector2(arrow.rectTransform.anchoredPosition.x, 34 + Mathf.Sin(Time.unscaledTime * 4) * 4);
            var k = Keyboard.current; if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Advance();
        }
    }
}
