using NoraDili;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>"Hangi yöne gideceksin?": oyuncu objelerden birini seçer. Yanlışta o yolda biraz ilerler, yol göçtüğü için geri döner ve yeniden seçer; doğru obje seçilince biter.</summary>
    public class DirectionGame : MinigameBase
    {
        [SerializeField] Image background; [SerializeField] Button optionTemplate; [SerializeField] AudioClip clickSound; bool chosen;
        public bool Choosing => !chosen;
        /// <summary>Nora yanlış yolda ilerliyor ya da geri dönüyor; bu sırada seçim yapılamaz.</summary>
        public bool Walking { get; private set; }
        CanvasGroup options;
        public int WrongChoices { get; private set; }
        protected override void OnBegin()
        {
            var s = Settings<DirectionSettings>(); if (!s) { Complete(); return; }
            background.sprite = s.background; background.enabled = s.background; optionTemplate.gameObject.SetActive(false); options = optionTemplate.transform.parent.gameObject.AddComponent<CanvasGroup>();
            foreach (var o in s.options)
            {
                var option = o; var b = Instantiate(optionTemplate, optionTemplate.transform.parent); b.name = "Secenek_" + o.title; b.gameObject.SetActive(true); b.GetComponentInChildren<TMP_Text>().Yaz(o.title);
                var i = b.transform.Find("Gorsel").GetComponent<Image>(); i.sprite = o.image; i.enabled = o.image; b.onClick.AddListener(() => Choose(option, i.rectTransform));
            }
        }
        void Choose(DirectionOption o, RectTransform image)
        {
            if (chosen || Walking) return; GameManager.Instance.Audio.PlayEffect(clickSound);
            if (o.correct) { chosen = true; feedback.Yaz(""); StartCoroutine(Accept(image)); return; }
            WrongChoices++; StartCoroutine(WalkAndReturn(o, image.position.x < background.rectTransform.position.x ? 1 : -1));
        }
        IEnumerator Accept(RectTransform r) { for (float t = 0; t < .6f; t += Time.unscaledDeltaTime) { r.localScale = Vector3.one * (1 + .12f * Mathf.SmoothStep(0, 1, t / .35f)); yield return null; } Complete(); }
        /// <summary>Görüntü seçilen yöne doğru yürür gibi yaklaşır, yazı çıkar, sonra geri çekilir.</summary>
        IEnumerator WalkAndReturn(DirectionOption o, int side)
        {
            Walking = true; feedback.Yaz(""); options.blocksRaycasts = false; var r = background.rectTransform; var tint = background.color;
            void Pose(float k, float step) { r.localScale = Vector3.one * (1 + .38f * k); r.anchoredPosition = new Vector2(side * 250 * k, Mathf.Abs(Mathf.Sin(step * 7)) * 9 * k); background.color = Color.Lerp(tint, Color.white, Mathf.Min(1, k * 3)); }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.4f) { options.alpha = 1 - t * 5; Pose(Mathf.SmoothStep(0, 1, t), t * 2.4f); yield return null; }
            feedback.Yaz(o.wrongText); GameManager.Instance.Audio.PlayVoice(o.wrongVoice); float oku = o.wrongVoice ? Mathf.Max(1.9f, o.wrongVoice.length - .6f) : 1.9f; for (float t = 0; t < oku; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.5f) { Pose(Mathf.SmoothStep(1, 0, t), t * 1.5f); options.alpha = t * 3 - 2; yield return null; }
            r.localScale = Vector3.one; r.anchoredPosition = Vector2.zero; background.color = tint; options.alpha = 1; options.blocksRaycasts = true; Walking = false;
        }
    }
}
