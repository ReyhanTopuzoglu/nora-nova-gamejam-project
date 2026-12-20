using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NoraVN
{
    /// <summary>Görünmez tıklama alanı: ekranın herhangi bir yerine tıklayınca diyalog ilerler.</summary>
    public class ClickArea : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Clicked?.Invoke(); }
    }
}
