using System;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Nora.Letter
{
    /// <summary>
    /// Collider2D üzerinde fare/dokunma tıklamasını algılar. Hem yeni Input System hem eski Input Manager ile çalışır.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LetterClickTarget : MonoBehaviour
    {
        [Tooltip("Boş bırakılırsa Camera.main kullanılır.")]
        [SerializeField] Camera targetCamera;
        [SerializeField] bool interactable;
        public UnityEvent onClicked = new UnityEvent();
        public event Action Clicked;

        Collider2D hitArea;

        public bool Interactable { get => interactable; set => interactable = value; }
        public Collider2D HitArea => hitArea ? hitArea : (hitArea = GetComponent<Collider2D>());

        void Awake()
        {
            hitArea = GetComponent<Collider2D>();
            if (!targetCamera) targetCamera = Camera.main;
        }

        void Update()
        {
            if (!interactable || !PressedThisFrame(out Vector2 screenPos)) return;
            if (!targetCamera) targetCamera = Camera.main;
            if (!targetCamera) return;
            float depth = Mathf.Abs(targetCamera.transform.position.z - transform.position.z);
            Vector3 world = targetCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
            if (HitArea.OverlapPoint(world)) SimulateClick();
        }

        /// <summary>Tıklamayı koddan tetikler (testler ve diğer sahneler için).</summary>
        public void SimulateClick()
        {
            Clicked?.Invoke();
            onClicked?.Invoke();
        }

        static bool PressedThisFrame(out Vector2 position)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                position = mouse.position.ReadValue();
                return true;
            }
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                position = touch.primaryTouch.position.ReadValue();
                return true;
            }
#else
            if (Input.GetMouseButtonDown(0))
            {
                position = Input.mousePosition;
                return true;
            }
#endif
            position = default;
            return false;
        }
    }
}
