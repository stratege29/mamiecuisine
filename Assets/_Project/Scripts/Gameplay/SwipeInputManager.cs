using System;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Detects swipe gestures on the grid (touch and mouse).
    /// Fires OnSwipeDetected with (fromGridPos, toGridPos) for valid swipes.
    /// </summary>
    public class SwipeInputManager : MonoBehaviour
    {
        /// <summary>
        /// Invoked when a valid swipe is detected: (fromGridPos, toGridPos).
        /// </summary>
        public event Action<Vector2Int, Vector2Int> OnSwipeDetected;

        private GridView _gridView;
        private Camera _mainCamera;
        private float _deadZone;
        private bool _isDragging;
        private Vector2 _startScreenPos;
        private Vector2Int _startGridPos;

        /// <summary>When true, input is ignored (e.g., during animations).</summary>
        public bool IsLocked { get; set; }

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
            // Touch input (mobile)
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        OnPointerDown(touch.position);
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        OnPointerUp(touch.position);
                        break;
                }
                return;
            }

            // Mouse input (editor)
            if (Input.GetMouseButtonDown(0))
                OnPointerDown(Input.mousePosition);
            else if (Input.GetMouseButtonUp(0))
                OnPointerUp(Input.mousePosition);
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

            // Check dead zone
            if (delta.magnitude < _deadZone) return;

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
