using System.Collections;
using System.Collections.Generic;
using NoraDili;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Karakter kartları: küçük kartlardan birine basınca o kart büyüyerek açılır, kendi Kapat düğmesiyle ya da Esc ile kapanır. Metinler karakter dosyalarından gelir.</summary>
    public class ProfilePanel : MonoBehaviour
    {
        [SerializeField] Button cardTemplate, close; [SerializeField] CanvasGroup window;
        [Header("Açılan kart")] [SerializeField] CanvasGroup detail; [SerializeField] RectTransform detailCard; [SerializeField] Button detailClose, detailCatcher;
        [SerializeField] TMP_Text title, subtitle, description, quote; [SerializeField] Image figure, portrait; [SerializeField] GameObject portraitFrame; [SerializeField] RawImage stageImage;
        [SerializeField] float seconds = .28f;
        readonly Dictionary<CharacterDefinition, Button> buttons = new Dictionary<CharacterDefinition, Button>(); Coroutine moving; bool wired;

        /// <summary>Açık olan büyük kart; yoksa boş.</summary>
        public CharacterDefinition Current { get; private set; }
        public bool Moving => moving != null;
        public Button CardButton(CharacterDefinition c) => buttons.TryGetValue(c, out var b) ? b : null;
        public int Count => buttons.Count;
        /// <summary>Açık kartın hareketli sahnesi; hareketli kartı olmayan karakterde boş.</summary>
        public CharacterCardStage Stage { get; private set; }

        void OnEnable()
        {
            if (!GameManager.Instance) return;
            if (!wired) { wired = true; close.onClick.AddListener(Close); detailClose.onClick.AddListener(HideCard); detailCatcher.onClick.AddListener(HideCard); }
            foreach (var b in buttons.Values) Destroy(b.gameObject); buttons.Clear(); cardTemplate.gameObject.SetActive(false);
            var list = GameManager.Instance.Config.characters.FindAll(c => c && c.showInProfile); list.Sort((a, b) => a.cardOrder.CompareTo(b.cardOrder));
            foreach (var c in list)
            {
                var d = c; var b = Instantiate(cardTemplate, cardTemplate.transform.parent); b.name = "Kart_" + c.id; b.gameObject.SetActive(true); b.onClick.AddListener(() => Show(d)); buttons[c] = b;
                b.transform.Find("Ad").GetComponent<TMP_Text>().Yaz(c.displayName); b.transform.Find("Unvan").GetComponent<TMP_Text>().Yaz(c.cardTitle); var y = b.transform.Find("Portre/Yuz").GetComponent<Image>(); y.sprite = c.Portrait(null); y.enabled = y.sprite;
            }
            Current = null; moving = null; detail.gameObject.SetActive(false); Run(Grow(window, (RectTransform)window.transform, (RectTransform)window.transform, true, null));
        }
        void OnDisable() { moving = null; Current = null; DropStage(); }
        void DropStage() { if (Stage) Destroy(Stage.gameObject); Stage = null; if (stageImage) { stageImage.texture = null; stageImage.enabled = false; } }
        /// <summary>Sahne, oyunun kameralarının göremeyeceği uzak bir yerde kurulur ve yalnızca karta çizilir.</summary>
        void RaiseStage(CharacterDefinition c) { DropStage(); if (!c.cardStage || !stageImage) return; Stage = Instantiate(c.cardStage, new Vector3(0, 5000, 0), Quaternion.identity); stageImage.color = new Color(1, 1, 1, 0); Stage.Open(stageImage); }

        public void Show(CharacterDefinition c)
        {
            if (Moving && Current) return; Current = c; title.Yaz(c.displayName); subtitle.Yaz(c.cardTitle); description.Yaz(c.cardText); quote.Yaz(c.quote);
            var p = c.Pose(null); var s = p?.sprite; figure.gameObject.SetActive(s && !(c.cardStage && stageImage)); figure.sprite = s; portraitFrame.SetActive(!s && !(c.cardStage && stageImage)); portrait.sprite = c.Portrait(null);
            detail.gameObject.SetActive(true); RaiseStage(c); Run(Grow(detail, detailCard, From(c), true, null));
        }
        public void HideCard() { if (!Current || Moving) return; if (Stage) Stage.Pause(); Run(Grow(detail, detailCard, From(Current), false, () => { detail.gameObject.SetActive(false); Current = null; DropStage(); })); }
        public void Close() { if (Moving) return; Run(Grow(window, (RectTransform)window.transform, (RectTransform)window.transform, false, () => gameObject.SetActive(false))); }
        /// <summary>Esc: önce açık kart, sonra kart sayfası kapanır.</summary>
        public void Back() { if (Current) HideCard(); else Close(); }

        RectTransform From(CharacterDefinition c) => buttons.TryGetValue(c, out var b) ? (RectTransform)b.transform : detailCard;
        void Run(IEnumerator e) { if (moving != null) StopCoroutine(moving); moving = StartCoroutine(e); }
        /// <summary>Kart, kendi küçük kartının yerinden büyüyerek gelir ve oraya döner.</summary>
        IEnumerator Grow(CanvasGroup g, RectTransform r, RectTransform from, bool open, System.Action done)
        {
            g.interactable = false; bool self = r == from; Vector3 small = self ? Vector3.one * .94f : Vector3.one * .3f, start = Vector3.zero; if (!self) start = r.parent.InverseTransformPoint(from.TransformPoint(from.rect.center));
            for (float t = 0; t < 1; )
            {
                t = Mathf.Min(1, t + Mathf.Min(Time.unscaledDeltaTime, .05f) / Mathf.Max(.05f, seconds)); float k = Mathf.SmoothStep(0, 1, open ? t : 1 - t); g.alpha = k; r.localScale = Vector3.LerpUnclamped(small, Vector3.one, k);
                if (!self) r.localPosition = Vector3.Lerp(start, Vector3.zero, k); yield return null;
            }
            g.interactable = true; moving = null; done?.Invoke();
        }
    }
}
