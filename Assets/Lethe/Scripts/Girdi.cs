using UnityEngine;
using UnityEngine.InputSystem;

namespace LetheGolu
{
    /// <summary>Girdinin tek okunduğu yer ve piksel düzeni yardımcıları.</summary>
    public static class Girdi
    {
        public const int En = 480, Boy = 270; public const float PPU = 16;

        public static Vector2 Hareket
        {
            get
            {
                var k = Keyboard.current; if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                return new Vector2(x, y).normalized;
            }
        }
        public static bool Tik => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Onay => Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
        public static bool Cikis => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// <summary>İmlecin sahnedeki yeri. Pixel Perfect Camera sahneyi ekrana oranını bozmadan sığdırır; aynı hesap burada yapılır.</summary>
        public static Vector2 Imlec => Mouse.current != null ? EkrandanDunyaya(Mouse.current.position.ReadValue()) : Vector2.one * -99;
        static float Olcek => Mathf.Min(Screen.width / (float)En, Screen.height / (float)Boy);
        public static Vector2 EkrandanDunyaya(Vector2 e) => ((e - new Vector2(Screen.width, Screen.height) / 2) / Olcek + new Vector2(En, Boy) / 2) / PPU;
        public static Vector2 DunyadanEkrana(Vector2 d) => (d * PPU - new Vector2(En, Boy) / 2) * Olcek + new Vector2(Screen.width, Screen.height) / 2;
        public static Vector3 Oturt(Vector3 p) => new Vector3(Mathf.Round(p.x * PPU) / PPU, Mathf.Round(p.y * PPU) / PPU, p.z);
    }
}
