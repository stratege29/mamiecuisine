using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Detects swipe gestures on the grid (touch and mouse) using the new Input System.
    /// Fires OnSwipeDetected with (fromGridPos, toGridPos) for valid swipes.
    /// </summary>
    public class SwipeInputManager : MonoBehaviour
    {
        /// <summary>
        /// Invoked when a valid swipe is detected: (fromGridPos, toGridPos).
        /// </summary>
        public event Action<Vector2Int, Vector2Int> OnSwipeDetected;

        /// <summary>
        /// Invoked when a tap (short press without swipe) is detected on a grid cell.
        /// Used by targeting mode (Pilon, Main de Mamie) to select tiles.
        /// </summary>
        public event Action<Vector2Int> OnTapDetected;

        private GridView _gridView;
        private Camera _mainCamera;
        private float _deadZone;
        private bool _isDragging;
        private Vector2 _startScreenPos;
        private Vector2Int _startGridPos;

        /// <summary>When true, input is ignored (e.g., during animations).</summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Cancels any in-progress drag. Called when input is locked (e.g. pause)
        /// so that a stale drag does not block future swipes on resume.
        /// </summary>
        public void ResetDragState()
        {
            _isDragging = false;
        }

        public void Initialize(GridView gridView)
        {
            _gridView = gridView;
            _mainCamera = Camera.main;
            _deadZone = GameConstants.SWIPE_DEAD_ZONE;
        }

        private void Update()
        {
            if (IsLocked || _gridView == null) return;

            HandleInput();
        }

        private void HandleInput()
        {
            // Ignore input when pointer is over UI (buttons, panels, etc.)
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Touch input (mobile)
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;

                // For touch, also check IsPointerOverGameObject with touch ID
                if (primaryTouch.press.wasPressedThisFrame)
                {
                    if (EventSystem.current != null &&
                        EventSystem.current.IsPointerOverGameObject(primaryTouch.touchId.ReadValue()))
                        return;

                    OnPointerDown(primaryTouch.position.ReadValue());
                    return;
                }
                if (primaryTouch.press.wasReleasedThisFrame)
                {
                    OnPointerUp(primaryTouch.position.ReadValue());
                    return;
                }
                // If touch is active, don't process mouse
                if (primaryTouch.press.isPressed)
                    return;
            }

            // Mouse input (editor / desktop)
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
                OnPointerDown(mouse.position.ReadValue());
            else if (mouse.leftButton.wasReleasedThisFrame)
                OnPointerUp(mouse.position.ReadValue());
        }

        private void OnPointerDown(Vector2 screenPos)
        {
            _startScreenPos = screenPos;
            _isDragging = true;

            Vector3 worldPos = _mainCamera.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));
            _startGridPos = _gridView.WorldToGridPosition(worldPos);
        }

        private void OnPointerUp(Vector2 screenPos)
        {
            if (!_isDragging) return;
            _isDragging = false;

            Vector2 delta = screenPos - _startScreenPos;

            // Check dead zone - if within dead zone, it's a tap not a swipe
            if (delta.magnitude < _deadZone)
            {
                OnTapDetected?.Invoke(_startGridPos);
                return;
            }

            // Determine swipe direction (largest axis)
            Vector2Int direction;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                direction = delta.x > 0 ? Vector2Int.right : Vector2Int.left;
            else
                direction = delta.y > 0 ? Vector2Int.up : Vector2Int.down;

            Vector2Int targetGridPos = _startGridPos + direction;

            OnSwipeDetected?.Invoke(_startGridPos, targetGridPos);
        }
    }
}
