using NoraDili;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    public class ChoiceManager : MonoBehaviour
    {
        [SerializeField] GameObject root; [SerializeField] TMP_Text prompt; [SerializeField] Button template;
        [SerializeField, Tooltip("Diyaloğu hızlı geçerken yanlışlıkla seçim yapılmasın diye, açıldıktan sonraki bekleme (saniye).")] float guardSeconds = .25f;
        readonly List<Button> buttons = new List<Button>(); Action<int> onPicked; float openFor;
        public bool IsOpen => root.activeSelf; public int Count => buttons.Count;

        void Awake() { template.gameObject.SetActive(false); root.SetActive(false); }
        // Takılan tek bir uzun kare bekleme süresini tüketmesin diye her kare en çok 0,05 sn sayılır.
        void Update() { if (IsOpen) openFor += Mathf.Min(Time.unscaledDeltaTime, .05f); }
        public void Show(string promptText, List<StoryChoice> choices, Action<int> picked)
        {
            onPicked = picked; prompt.Yaz(promptText); prompt.gameObject.SetActive(!string.IsNullOrEmpty(promptText));
            foreach (var b in buttons) Destroy(b.gameObject);
            buttons.Clear();
            for (int i = 0; i < choices.Count; i++)
            {
                int n = i; var b = Instantiate(template, template.transform.parent); b.gameObject.SetActive(true);
                b.GetComponentInChildren<TMP_Text>().Yaz(choices[i].text); b.onClick.AddListener(() => { if (openFor >= guardSeconds) Pick(n); }); buttons.Add(b);
            }
            openFor = 0; root.SetActive(true);
        }
        public void Pick(int index) { if (!IsOpen) return; root.SetActive(false); var p = onPicked; onPicked = null; p?.Invoke(index); }
    }
}
