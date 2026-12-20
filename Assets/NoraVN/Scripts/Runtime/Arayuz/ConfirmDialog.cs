using NoraDili;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] TMP_Text message, yesLabel; [SerializeField] Button yes, no; Action onYes; bool wired;
        public bool IsOpen => gameObject.activeSelf;
        public void Ask(string text, string yesText, Action action)
        {
            if (!wired) { wired = true; yes.onClick.AddListener(Yes); no.onClick.AddListener(Close); }
            message.Yaz(text); yesLabel.Yaz(yesText); onYes = action; gameObject.SetActive(true);
        }
        public void Yes() { var a = onYes; Close(); a?.Invoke(); }
        public void Close() { onYes = null; gameObject.SetActive(false); }
    }
}
