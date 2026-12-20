using NoraDili;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NoraVN
{
    /// <summary>İmleç üstüne gelince nesnenin adını gösterir.</summary>
    public class HoverLabel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public TMP_Text Label; public string Text;
        public void OnPointerEnter(PointerEventData e) => Label.Yaz(Text);
        public void OnPointerExit(PointerEventData e) { if (Dil.Kaynak(Label) == Text) Label.Yaz(""); }
    }
}
