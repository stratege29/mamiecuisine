using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Blocks all input except within the spotlighted tutorial target area.
    /// Uses a full-screen raycast-blocking Image with an <see cref="ICanvasRaycastFilter"/>
    /// that lets through clicks inside the target RectTransform.
    ///
    /// Stays active (for event subscriptions) but toggles raycastTarget on the Image
    /// to enable/disable blocking without deactivating the GameObject.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class TutorialInputGate : MonoBehaviour, ICanvasRaycastFilter
    {
        private RectTransform _allowedTarget;
        private RectTransform _selfRect;
        private Canvas _rootCanvas;
        private Image _image;
        private bool _isBlocking;
        private float _padding = 16f;

        private void Awake()
        {
            _selfRect = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;

            _image = GetComponent<Image>();
            _image.color = Color.clear;
            _image.raycastTarget = false; // Start not blocking

            // Stretch to fill parent
            _selfRect.anchorMin = Vector2.zero;
            _selfRect.anchorMax = Vector2.one;
            _selfRect.offsetMin = Vector2.zero;
            _selfRect.offsetMax = Vector2.zero;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnTutorialStepChanged(GameEvents.TutorialStepChangedEvent evt)
        {
            if (evt.StepIndex < 0 || !evt.BlockInputOutsideTarget)
            {
                Deactivate();
                return;
            }

            if (!string.IsNullOrEmpty(evt.TargetId))
            {
                var target = SpotlightTargetRegistry.Get(evt.TargetId);
                Activate(target);
            }
            else
            {
                Activate(null);
            }
        }

        public void Activate(RectTransform allowedTarget)
        {
            _allowedTarget = allowedTarget;
            _isBlocking = true;
            _image.raycastTarget = true;
        }

        public void Deactivate()
        {
            _isBlocking = false;
            _allowedTarget = null;
            _image.raycastTarget = false;
        }

        /// <summary>
        /// ICanvasRaycastFilter: returns true to block the raycast at this point.
        /// Returns false (let through) if the point is inside the allowed target.
        /// </summary>
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!_isBlocking) return false;
            if (_allowedTarget == null) return true;
            return !IsPointInsideTarget(screenPoint, eventCamera);
        }

        private bool IsPointInsideTarget(Vector2 screenPoint, Camera eventCamera)
        {
            if (_allowedTarget == null) return false;

            Vector3[] corners = new Vector3[4];
            _allowedTarget.GetWorldCorners(corners);

            Camera cam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera
                : null;

            Vector2 min = Vector2.one * float.MaxValue;
            Vector2 max = Vector2.one * float.MinValue;

            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
                min = Vector2.Min(min, sp);
                max = Vector2.Max(max, sp);
            }

            min -= Vector2.one * _padding;
            max += Vector2.one * _padding;

            return screenPoint.x >= min.x && screenPoint.x <= max.x
                && screenPoint.y >= min.y && screenPoint.y <= max.y;
        }
    }
}
