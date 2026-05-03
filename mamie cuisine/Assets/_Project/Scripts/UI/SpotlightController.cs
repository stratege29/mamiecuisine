using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Dynamic spotlight that can target any registered RectTransform.
    /// Uses a mask-based approach: 4 dark panels surround the spotlight hole,
    /// creating a cutout effect without shaders.
    ///
    /// Subscribes to <see cref="GameEvents.TutorialStepChangedEvent"/> for automatic targeting.
    /// </summary>
    public class SpotlightController : MonoBehaviour
    {
        [Header("Panels (auto-created if null)")]
        [SerializeField] private RectTransform _panelTop;
        [SerializeField] private RectTransform _panelBottom;
        [SerializeField] private RectTransform _panelLeft;
        [SerializeField] private RectTransform _panelRight;

        [Header("Settings")]
        [SerializeField] private Color _overlayColor = new Color(0f, 0f, 0f, 0.7f);
        [SerializeField] private float _transitionDuration = 0.3f;
        [SerializeField] private float _padding = 16f;

        private Canvas _parentCanvas;
        private RectTransform _canvasRect;
        private bool _isShowing;

        private CanvasGroup _canvasGroup;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            if (_parentCanvas != null)
                _canvasRect = _parentCanvas.GetComponent<RectTransform>();

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            EnsurePanelsCreated();
            HideImmediate();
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
            Debug.Log($"[SpotlightController] OnTutorialStepChanged: stepIdx={evt.StepIndex}, targetId='{evt.TargetId}'");

            if (evt.StepIndex < 0)
            {
                Hide();
                return;
            }

            if (!string.IsNullOrEmpty(evt.TargetId))
            {
                var target = SpotlightTargetRegistry.Get(evt.TargetId);
                Debug.Log($"[SpotlightController] Registry.Get('{evt.TargetId}') = {(target != null ? target.name : "NULL")}");
                if (target != null)
                {
                    ShowOnTarget(target);
                    return;
                }
            }

            Debug.Log("[SpotlightController] Falling back to ShowFullOverlay (no target found)");
            ShowFullOverlay();
        }

        /// <summary>
        /// Positions the spotlight hole around the given RectTransform with padding.
        /// </summary>
        public void ShowOnTarget(RectTransform target)
        {
            if (_canvasRect == null || target == null) return;

            // Convert target bounds to our canvas space
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);

            // Convert world corners to canvas local space
            Vector2 min = Vector2.one * float.MaxValue;
            Vector2 max = Vector2.one * float.MinValue;

            for (int i = 0; i < 4; i++)
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect,
                    RectTransformUtility.WorldToScreenPoint(_parentCanvas.worldCamera, corners[i]),
                    _parentCanvas.worldCamera,
                    out local);

                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            // Apply padding
            min -= Vector2.one * _padding;
            max += Vector2.one * _padding;

            // Canvas dimensions (local)
            Vector2 canvasSize = _canvasRect.rect.size;
            Vector2 canvasMin = new Vector2(-canvasSize.x * _canvasRect.pivot.x, -canvasSize.y * _canvasRect.pivot.y);
            Vector2 canvasMax = canvasMin + canvasSize;

            // Position the 4 panels around the hole
            PositionPanel(_panelTop, canvasMin.x, max.y, canvasMax.x, canvasMax.y);
            PositionPanel(_panelBottom, canvasMin.x, canvasMin.y, canvasMax.x, min.y);
            PositionPanel(_panelLeft, canvasMin.x, min.y, min.x, max.y);
            PositionPanel(_panelRight, max.x, min.y, canvasMax.x, max.y);

            if (!_isShowing)
            {
                _isShowing = true;
                FadeIn();
            }
        }

        /// <summary>
        /// Shows full dark overlay with no hole (for non-targeted steps).
        /// </summary>
        public void ShowFullOverlay()
        {
            if (_canvasRect == null) return;

            Vector2 canvasSize = _canvasRect.rect.size;
            Vector2 canvasMin = new Vector2(-canvasSize.x * _canvasRect.pivot.x, -canvasSize.y * _canvasRect.pivot.y);
            Vector2 canvasMax = canvasMin + canvasSize;

            // Top panel covers everything, others are zero-sized
            PositionPanel(_panelTop, canvasMin.x, canvasMin.y, canvasMax.x, canvasMax.y);
            PositionPanel(_panelBottom, 0, 0, 0, 0);
            PositionPanel(_panelLeft, 0, 0, 0, 0);
            PositionPanel(_panelRight, 0, 0, 0, 0);

            if (!_isShowing)
            {
                _isShowing = true;
                FadeIn();
            }
        }

        public void Hide()
        {
            if (!_isShowing) return;
            _isShowing = false;

            _canvasGroup.DOKill();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.DOFade(0f, _transitionDuration).SetEase(Ease.InQuad);
        }

        private void HideImmediate()
        {
            _isShowing = false;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
            }
            // Zero-size all panels so nothing is visible
            PositionPanel(_panelTop, 0, 0, 0, 0);
            PositionPanel(_panelBottom, 0, 0, 0, 0);
            PositionPanel(_panelLeft, 0, 0, 0, 0);
            PositionPanel(_panelRight, 0, 0, 0, 0);
        }

        private void FadeIn()
        {
            _canvasGroup.DOKill();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.DOFade(1f, _transitionDuration).SetEase(Ease.OutQuad);
        }

        private void PositionPanel(RectTransform panel, float xMin, float yMin, float xMax, float yMax)
        {
            if (panel == null) return;
            // Use anchored positioning relative to canvas
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.zero;
            panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(xMin, yMin);
            panel.sizeDelta = new Vector2(Mathf.Max(0, xMax - xMin), Mathf.Max(0, yMax - yMin));
        }

        private void EnsurePanelsCreated()
        {
            if (_panelTop == null) _panelTop = CreatePanel("SpotlightTop");
            if (_panelBottom == null) _panelBottom = CreatePanel("SpotlightBottom");
            if (_panelLeft == null) _panelLeft = CreatePanel("SpotlightLeft");
            if (_panelRight == null) _panelRight = CreatePanel("SpotlightRight");
        }

        private RectTransform CreatePanel(string panelName)
        {
            var go = new GameObject(panelName);
            go.transform.SetParent(transform, false);

            var rect = go.AddComponent<RectTransform>();

            var img = go.AddComponent<Image>();
            img.color = _overlayColor;
            img.raycastTarget = false; // Input gate handles blocking separately

            return rect;
        }
    }
}
