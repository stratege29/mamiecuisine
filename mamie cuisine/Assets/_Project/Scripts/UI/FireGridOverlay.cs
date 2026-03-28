using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Visual overlay around the kitchen grid that reflects the current fire zone.
    /// Provides at-a-glance feedback without the player needing to look at the fire gauge.
    ///
    /// Uses the FireZone string from <see cref="GameEvents.FireGaugeChangedEvent"/> to drive
    /// color and pulse, staying in exact sync with FireGaugeManager zone logic.
    ///
    /// Zones and their visual intent:
    ///   Cold  (0-20)  : red pulsing border    - DANGER, immediate attention required
    ///   Tepid (20-33) : dim red tint           - warning, fire dropping
    ///   Ok    (33-50) : invisible              - neutral, no distraction
    ///   Good  (50-66) : subtle warm amber glow - encouragement
    ///   Hot   (66-100): golden pulsing border  - bonus state, energetic feedback
    ///
    /// Setup in Unity Editor:
    ///   1. Add a child Image inside the KitchenHud Canvas, stretched to cover the grid area.
    ///   2. Assign a 9-sliced border/frame sprite (transparent center, colored edge).
    ///   3. Add a CanvasGroup sibling or on the same GameObject for global alpha control (optional).
    ///   4. Attach this component and wire _borderImage in the inspector.
    ///   5. Disable Raycast Target on the Image - this overlay is purely visual.
    /// </summary>
    public class FireGridOverlay : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image _borderImage;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Zone Colors")]
        [SerializeField] private Color _coldColor  = new Color(1f, 0.10f, 0.10f, 0.60f);
        [SerializeField] private Color _tepidColor = new Color(1f, 0.30f, 0.10f, 0.30f);
        [SerializeField] private Color _okColor    = new Color(1f, 1.00f, 1.00f, 0.00f); // fully transparent
        [SerializeField] private Color _goodColor  = new Color(1f, 0.70f, 0.20f, 0.20f);
        [SerializeField] private Color _hotColor   = new Color(1f, 0.85f, 0.00f, 0.50f);

        [Header("Animation")]
        [Tooltip("Pulse cycles per second in the Cold (danger) zone.")]
        [SerializeField] private float _dangerPulseSpeed = 3f;
        [Tooltip("Pulse cycles per second in the Hot (bonus) zone.")]
        [SerializeField] private float _hotPulseSpeed = 1.5f;
        [Tooltip("Speed at which the overlay color transitions between zones (higher = snappier).")]
        [SerializeField] private float _transitionSpeed = 3f;

        [Header("Grid Tracking")]
        [Tooltip("Extra padding in pixels around the grid bounds. Negative = tighter fit.")]
        [SerializeField] private float _gridPadding = 8f;
        [Tooltip("If true, auto-fits to the world-space grid each frame. If false, uses fixed anchors set in Editor.")]
        [SerializeField] private bool _autoFitToGrid = true;

        // --- Runtime state ---
        private Color _targetColor;
        private Color _currentColor;
        private bool _isDanger;
        private bool _isHot;
        private Canvas _parentCanvas;
        private RectTransform _rectTransform;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _parentCanvas = GetComponentInParent<Canvas>();

            // Start fully invisible; state will be driven by events.
            _targetColor  = _okColor;
            _currentColor = _okColor;

            if (_borderImage != null)
                _borderImage.color = _okColor;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireChanged);

            // Reset to neutral state whenever the overlay re-enables
            // (e.g. returning from pause, scene reload).
            _targetColor  = _okColor;
            _currentColor = _okColor;
            _isDanger     = false;
            _isHot        = false;

            if (_borderImage != null)
                _borderImage.color = _okColor;
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireChanged);
        }

        // -----------------------------------------------------------------
        // Event handler
        // -----------------------------------------------------------------

        private void OnFireChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            // Use the authoritative FireZone string from FireGaugeManager rather than
            // re-evaluating raw CurrentValue against thresholds here.  This guarantees
            // the overlay is always in sync with the canonical zone logic.
            switch (evt.FireZone)
            {
                case "Cold":
                    _targetColor = _coldColor;
                    _isDanger    = true;
                    _isHot       = false;
                    break;

                case "Tepid":
                    _targetColor = _tepidColor;
                    _isDanger    = false;
                    _isHot       = false;
                    break;

                case "Ok":
                    _targetColor = _okColor;
                    _isDanger    = false;
                    _isHot       = false;
                    break;

                case "Good":
                    _targetColor = _goodColor;
                    _isDanger    = false;
                    _isHot       = false;
                    break;

                case "Hot":
                    _targetColor = _hotColor;
                    _isDanger    = false;
                    _isHot       = true;
                    break;

                default:
                    // Unknown zone - fall back to neutral
                    _targetColor = _okColor;
                    _isDanger    = false;
                    _isHot       = false;
                    break;
            }
        }

        // -----------------------------------------------------------------
        // Per-frame update
        // -----------------------------------------------------------------

        private void Update()
        {
            if (_borderImage == null) return;

            // Auto-fit overlay to match the world-space grid bounds
            if (_autoFitToGrid)
                FitToGrid();

            // Smoothly lerp toward the target color.
            _currentColor = Color.Lerp(_currentColor, _targetColor, Time.deltaTime * _transitionSpeed);

            if (_isDanger)
            {
                // Pulse alpha between a low floor and the full danger alpha.
                float pulse = (Mathf.Sin(Time.time * _dangerPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                Color c = _currentColor;
                c.a = Mathf.Lerp(0.15f, _coldColor.a, pulse);
                _borderImage.color = c;
            }
            else if (_isHot)
            {
                // Gentle pulse between half and full hot alpha.
                float pulse = (Mathf.Sin(Time.time * _hotPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                Color c = _currentColor;
                c.a = Mathf.Lerp(_hotColor.a * 0.5f, _hotColor.a, pulse);
                _borderImage.color = c;
            }
            else
            {
                _borderImage.color = _currentColor;
            }
        }

        // -----------------------------------------------------------------
        // Grid auto-fit
        // -----------------------------------------------------------------

        /// <summary>
        /// Positions this RectTransform to exactly cover the world-space grid
        /// by reading the GridView bounds and converting to screen-space.
        /// Runs each frame so it stays in sync after camera adjustments.
        /// </summary>
        private void FitToGrid()
        {
            if (_rectTransform == null || _parentCanvas == null) return;

            var cam = Camera.main;
            if (cam == null) return;

            // Find the GridView in the scene (cached after first find)
            if (_cachedGridView == null)
            {
                _cachedGridView = Object.FindAnyObjectByType<Gameplay.GridView>();
                if (_cachedGridView == null) return;
            }

            // Get grid world bounds from GridView
            float totalW = _cachedGridView.TotalWidth;
            float totalH = _cachedGridView.TotalHeight;
            if (totalW <= 0 || totalH <= 0) return;

            Vector3 gridCenter = _cachedGridView.transform.position;
            float halfW = totalW / 2f;
            float halfH = totalH / 2f;

            // Grid corners in world space
            Vector3 bottomLeft = gridCenter + new Vector3(-halfW, -halfH, 0f);
            Vector3 topRight   = gridCenter + new Vector3( halfW,  halfH, 0f);

            // Convert to screen space
            Vector2 screenBL = cam.WorldToScreenPoint(bottomLeft);
            Vector2 screenTR = cam.WorldToScreenPoint(topRight);

            // Convert screen coords to canvas local coords
            RectTransform canvasRect = _parentCanvas.GetComponent<RectTransform>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenBL, _parentCanvas.worldCamera, out Vector2 localBL);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenTR, _parentCanvas.worldCamera, out Vector2 localTR);

            // Apply padding
            localBL -= new Vector2(_gridPadding, _gridPadding);
            localTR += new Vector2(_gridPadding, _gridPadding);

            // Set RectTransform to cover exactly the grid area
            // Use anchors at center (0.5, 0.5) and drive position/size directly
            _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            Vector2 center = (localBL + localTR) / 2f;
            Vector2 size = localTR - localBL;

            _rectTransform.anchoredPosition = center;
            _rectTransform.sizeDelta = size;
        }

        private Gameplay.GridView _cachedGridView;
    }
}
