using System;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PocketWatch
{
    /// <summary>
    /// Fareyle saate tıklanmasını algılar. Collider2D + Physics2D tabanlıdır, böylece hem yeni
    /// Input System hem de eski Input Manager ile çalışır (OnMouseDown yeni Input System'de çalışmaz).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ClockClickDetector : MonoBehaviour
    {
        [Tooltip("Boş bırakılırsa Camera.main kullanılır.")]
        [SerializeField] Camera targetCamera;

        [Tooltip("Inspector'dan ek tepki bağlamak için.")]
        public UnityEvent onClicked = new UnityEvent();

        public event Action Clicked;

        Collider2D hitArea;

        void Awake()
        {
            hitArea = GetComponent<Collider2D>();
            if (!targetCamera) targetCamera = Camera.main;
        }

        void Update()
        {
            if (!PressedThisFrame(out Vector2 screenPos)) return;

            if (!targetCamera) targetCamera = Camera.main;
            if (!targetCamera) return;

            float depth = Mathf.Abs(targetCamera.transform.position.z - transform.position.z);
            Vector3 world = targetCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));

            if (hitArea.OverlapPoint(world))
            {
                Clicked?.Invoke();
                onClicked?.Invoke();
            }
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
