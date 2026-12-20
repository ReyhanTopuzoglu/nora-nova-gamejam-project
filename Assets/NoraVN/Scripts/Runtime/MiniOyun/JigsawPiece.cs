using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Tek bir yapboz parçası: yalnızca sürüklemeyi bildirir, kuralları JigsawGame bilir.</summary>
    public class JigsawPiece : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public JigsawGame Game; public Image Image; public Vector2 Home; public bool Locked; Vector2 grab;
        public RectTransform Rect => (RectTransform)transform;
        bool Local(PointerEventData e, out Vector2 p) => RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent, e.position, e.pressEventCamera, out p);
        public void OnPointerDown(PointerEventData e) { if (Locked) return; transform.SetAsLastSibling(); if (Local(e, out var p)) grab = Rect.anchoredPosition - p; }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { if (!Locked && Local(e, out var p)) Rect.anchoredPosition = Game.Clamp(p + grab); }
        public void OnEndDrag(PointerEventData e) { if (!Locked) Game.Drop(this); }
    }
}
