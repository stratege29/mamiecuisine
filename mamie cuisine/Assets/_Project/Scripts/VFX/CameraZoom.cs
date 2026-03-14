using UnityEngine;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Attaches to the main Camera and applies a subtle orthographic zoom-in effect
    /// on cascade combos of depth 3 or higher, then snaps back to the original size.
    ///
    /// The component guards against perspective cameras and logs a warning if one is
    /// detected, because DOTween's orthographicSize target would be meaningless there.
    ///
    /// Hierarchy setup:
    ///   Main Camera (Camera component, Projection = Orthographic)
    ///     └─ CameraZoom (this component)
    ///
    /// Overlapping zoom requests kill the previous tween before starting a new one
    /// so the camera always returns to _originalOrthoSize cleanly.
    /// </summary>
    public class CameraZoom : MonoBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Zoom Settings")]
        [Tooltip("Minimum cascade depth required to trigger a zoom.")]
        [SerializeField] private int _minCascadeDepth = 3;

        [Tooltip("Time (s) to zoom in to the reduced orthographic size.")]
        [SerializeField] private float _zoomInDuration = 0.3f;

        [Tooltip("Time (s) to hold the zoomed-in view before zooming back out.")]
        [SerializeField] private float _holdDuration = 0.5f;

        [Tooltip("Time (s) to zoom back to the original orthographic size.")]
        [SerializeField] private float _zoomOutDuration = 0.3f;

        // ─── Private state ────────────────────────────────────────────────────────

        private Camera   _camera;
        private float    _originalOrthoSize;
        private Sequence _activeSequence;

        // ─── Unity lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (_camera == null) return;

            if (!_camera.orthographic)
            {
                Debug.LogWarning(
                    "[CameraZoom] The attached Camera is not orthographic. " +
                    "CameraZoom only supports orthographic cameras and will do nothing.",
                    this);
                return;
            }

            _originalOrthoSize = _camera.orthographicSize;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            StopZoom();
        }

        private void OnDestroy()
        {
            StopZoom();
        }

        // ─── Event handler ────────────────────────────────────────────────────────

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (_camera == null || !_camera.orthographic) return;
            if (evt.CascadeDepth < _minCascadeDepth) return;

            // Kill any in-progress zoom so we always start from a known size.
            StopZoom();

            float zoomedSize = _originalOrthoSize - GameConstants.VFX_CAMERA_ZOOM_AMOUNT;
            zoomedSize = Mathf.Max(zoomedSize, 0.1f); // Clamp to avoid zero/negative

            _activeSequence = DOTween.Sequence()
                // Zoom in
                .Append(DOTween
                    .To(
                        () => _camera.orthographicSize,
                        s  => _camera.orthographicSize = s,
                        zoomedSize,
                        _zoomInDuration)
                    .SetEase(Ease.InOutSine))
                // Hold
                .AppendInterval(_holdDuration)
                // Zoom back out
                .Append(DOTween
                    .To(
                        () => _camera.orthographicSize,
                        s  => _camera.orthographicSize = s,
                        _originalOrthoSize,
                        _zoomOutDuration)
                    .SetEase(Ease.InOutSine))
                // Safety net: guarantee restoration even if the sequence is killed
                .OnKill(() =>
                {
                    if (_camera != null)
                        _camera.orthographicSize = _originalOrthoSize;
                });
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private void StopZoom()
        {
            _activeSequence?.Kill();   // OnKill callback restores _originalOrthoSize
            _activeSequence = null;
        }
    }
}
