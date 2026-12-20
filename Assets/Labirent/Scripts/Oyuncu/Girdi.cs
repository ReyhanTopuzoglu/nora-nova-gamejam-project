using UnityEngine;
using UnityEngine.InputSystem;

namespace LumiLabirent
{
    /// <summary>Girdinin tek okunduğu yer (WASD, yön tuşları, E, Enter, Esc, Q, M, fare).</summary>
    public static class Girdi
    {
        public static Vector2 Hareket
        {
            get
            {
                var k = Keyboard.current; if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1);
            }
        }
        public static bool Etkilesim => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        public static bool Onay => Etkilesim || (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame));
        public static bool Duraklat => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        public static bool Harita => Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
        public static bool Tik => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static Vector2 Imlec => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool Cik => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
    }
}
