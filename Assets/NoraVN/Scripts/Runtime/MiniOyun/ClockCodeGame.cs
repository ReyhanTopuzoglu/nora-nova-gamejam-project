using NoraDili;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Yol Ayrımı: oyuncu saate ve ipuçlarına bakıp dört haneli şifreyi girer.</summary>
    public class ClockCodeGame : MinigameBase
    {
        [SerializeField] Image background; [SerializeField] RectTransform hourHand, minuteHand, shake; [SerializeField] TMP_Text display, clueText;
        [SerializeField] Button clueTemplate, erase, submit, finish; [SerializeField] Button[] digits; [SerializeField] AudioClip keySound;
        ClockCodeSettings s; string entry = "";
        public bool Opened { get; private set; }
        public int WrongCount { get; private set; }

        protected override void OnBegin()
        {
            s = Settings<ClockCodeSettings>(); if (!s) { Complete(); return; }
            background.sprite = s.background; background.enabled = s.background;
            minuteHand.localEulerAngles = new Vector3(0, 0, -6f * s.clockMinute); hourHand.localEulerAngles = new Vector3(0, 0, -30f * (s.clockHour % 12 + s.clockMinute / 60f));
            for (int i = 0; i < digits.Length; i++) { int k = i; digits[i].onClick.AddListener(() => Press(k)); }
            erase.onClick.AddListener(Erase); submit.onClick.AddListener(Submit); finish.onClick.AddListener(Finish); finish.gameObject.SetActive(false); clueTemplate.gameObject.SetActive(false); clueText.Yaz("");
            foreach (var c in s.clues)
            {
                var clue = c; var b = Instantiate(clueTemplate, clueTemplate.transform.parent); b.gameObject.SetActive(true);
                b.GetComponentInChildren<TMP_Text>().Yaz(c.title); b.onClick.AddListener(() => clueText.Yaz(clue.text));
            }
            Draw();
        }
        void Draw() { string p = entry.PadRight(4, '_'); display.text = $"{p[0]} {p[1]} : {p[2]} {p[3]}"; }
        void Click() => GameManager.Instance.Audio.PlayEffect(keySound);
        public void Press(int digit) { if (Opened || entry.Length >= 4) return; entry += digit; feedback.Yaz(""); Click(); Draw(); }
        public void Erase() { if (Opened || entry.Length == 0) return; entry = entry.Substring(0, entry.Length - 1); Click(); Draw(); }
        public void Submit()
        {
            if (Opened) return;
            if (entry.Length < 4) { feedback.Yaz("Dört rakam girmelisin."); return; }
            if (entry == s.code) { Opened = true; display.color = new Color(1, .88f, .6f); feedback.Yaz(s.rightMessage); GameManager.Instance.Audio.PlayVoice(s.rightVoice); finish.gameObject.SetActive(true); submit.gameObject.SetActive(false); return; }
            WrongCount++; feedback.Yaz(s.hintAfter > 0 && WrongCount >= s.hintAfter && !string.IsNullOrEmpty(s.extraHint) ? s.extraHint : s.wrongMessage); entry = ""; Draw(); StartCoroutine(Shake());
        }
        public void Finish() { if (Opened) Complete(); }
        IEnumerator Shake()
        {
            float y = shake.anchoredPosition.y, x = 0; for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { x = Mathf.Sin(t * 55) * 14 * (1 - t / .4f); shake.anchoredPosition = new Vector2(x, y); yield return null; }
            shake.anchoredPosition = new Vector2(0, y);
        }
    }
}
