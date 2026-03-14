using UnityEngine;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays floating score popup text ("+100", "+500 x3!") at match positions.
    /// Subscribes to ScorePopupEvent and animates text toward the on-screen score counter.
    ///
    /// Sprint 10: Score feedback system.
    /// Sprint 15 improvements:
    ///   - Bezier curve motion (DOPath CatmullRom) toward the score counter RectTransform
    ///     when _scoreCounterTarget is assigned; falls back to straight-up float otherwise.
    ///   - Color is automatically chosen from four tiers based on the point value.
    ///   - Scale grows logarithmically with point value for extra visual weight on big scores.
    ///
    /// Hierarchy:
    ///   Canvas (Screen Space - Overlay or Camera)
    ///     ScorePopupUI  [this component]
    ///       PopupContainer  [_popupContainer - RectTransform]
    ///         (pooled TextMeshProUGUI children created at runtime)
    ///
    /// Wire _scoreCounterTarget to the RectTransform of the score display TextMeshPro
    /// if you want curved motion; leave it null for the legacy straight-up behaviour.
    /// </summary>
    public class ScorePopupUI : MonoBehaviour
    {
        // -----------------------------------------------------------------
        // Inspector fields
        // -----------------------------------------------------------------

        [Header("Popup Settings")]
        [SerializeField] private TextMeshProUGUI _popupPrefab;
        [SerializeField] private RectTransform _popupContainer;
        [SerializeField] private int _poolSize = 5;

        [Header("Bezier Target (optional)")]
        [Tooltip("Assign the score counter RectTransform to enable curved motion. " +
                 "Leave empty to keep straight-up float.")]
        [SerializeField] private RectTransform _scoreCounterTarget;

        [Header("Animation")]
        [SerializeField] private float _floatDistance = 80f;
        [SerializeField] private float _duration = 1.0f;
        [SerializeField] private float _scaleInDuration = 0.12f;

        [Header("Score Tier Colors")]
        [Tooltip("Points < 50")]
        [SerializeField] private Color _colorTier0 = Color.white;
        [Tooltip("Points 50-99")]
        [SerializeField] private Color _colorTier1 = new Color(1f, 1f, 0.7f);
        [Tooltip("Points 100-199")]
        [SerializeField] private Color _colorTier2 = new Color(1f, 0.9f, 0.2f);
        [Tooltip("Points 200+")]
        [SerializeField] private Color _colorTier3 = new Color(1f, 0.75f, 0.1f);

        [Header("Recipe Override Color")]
        [Tooltip("Overrides tier color when IsRecipeMatch is true.")]
        [SerializeField] private Color _recipeMatchColor = new Color(1f, 0.85f, 0.2f);

        // -----------------------------------------------------------------
        // Private state
        // -----------------------------------------------------------------

        private TextMeshProUGUI[] _pool;
        private int _nextPoolIndex;
        private Camera _mainCamera;

        // -----------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------

        private void Start()
        {
            _mainCamera = Camera.main;

            GameEvents.Subscribe<GameEvents.ScorePopupEvent>(OnScorePopup);

            if (_popupPrefab != null && _popupContainer != null)
            {
                _pool = new TextMeshProUGUI[_poolSize];

                for (int i = 0; i < _poolSize; i++)
                {
                    TextMeshProUGUI popup = Instantiate(_popupPrefab, _popupContainer);
                    popup.raycastTarget = false;
                    popup.gameObject.SetActive(false);
                    _pool[i] = popup;
                }
            }
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.ScorePopupEvent>(OnScorePopup);
        }

        // -----------------------------------------------------------------
        // Event handler
        // -----------------------------------------------------------------

        private void OnScorePopup(GameEvents.ScorePopupEvent evt)
        {
            if (_pool == null || _mainCamera == null) return;

            // Convert world position to anchored canvas position
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(evt.WorldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _popupContainer, screenPos, null, out Vector2 localPos);

            TextMeshProUGUI popup = _pool[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _poolSize;

            // Kill any tween still running on this slot
            DOTween.Kill(popup.rectTransform);

            // Format text
            string text = $"+{evt.Points}";
            if (!string.IsNullOrEmpty(evt.MultiplierText))
                text += $" {evt.MultiplierText}";

            popup.text = text;

            // Color: recipe matches always use the recipe override; otherwise tier by score
            popup.color = evt.IsRecipeMatch
                ? _recipeMatchColor
                : ScoreToColor(evt.Points);

            // Scale: logarithmic growth for visual weight
            float baseScale = 1f + Mathf.Log10(Mathf.Max(evt.Points, 10)) * 0.15f;

            popup.rectTransform.anchoredPosition = localPos;
            popup.rectTransform.localScale = Vector3.zero;
            popup.gameObject.SetActive(true);

            // --- Animation ---
            if (_scoreCounterTarget != null)
            {
                AnimateCurved(popup, localPos, baseScale);
            }
            else
            {
                AnimateStraight(popup, localPos, baseScale);
            }
        }

        // -----------------------------------------------------------------
        // Animation variants
        // -----------------------------------------------------------------

        /// <summary>
        /// Curved path (DOPath CatmullRom) that arcs upward then swoops to the
        /// score counter position. Uses a control point directly above the spawn
        /// to create the arc.
        /// </summary>
        private void AnimateCurved(TextMeshProUGUI popup, Vector2 spawnLocal, float scale)
        {
            // Convert score counter screen position to local container space
            Vector2 targetLocal = ScreenToLocalPoint(_scoreCounterTarget.position);

            // Control point: midway horizontally, above the spawn vertically
            Vector2 controlPoint = new Vector2(
                (spawnLocal.x + targetLocal.x) * 0.5f,
                spawnLocal.y + _floatDistance
            );

            // DOPath expects world or local positions; we work in local (anchoredPosition) space.
            // Build the path as anchoredPosition waypoints.
            Vector3[] path =
            {
                new Vector3(controlPoint.x, controlPoint.y, 0f),
                new Vector3(targetLocal.x,  targetLocal.y,  0f)
            };

            Sequence seq = DOTween.Sequence().SetTarget(popup.rectTransform);

            // Scale punch at start
            seq.Append(
                popup.rectTransform.DOScale(Vector3.one * scale, _scaleInDuration)
                     .SetEase(Ease.OutBack)
            );

            // Curved move along CatmullRom path (local space)
            float moveDuration = _duration - _scaleInDuration;
            seq.Append(
                popup.rectTransform
                     .DOLocalPath(path, moveDuration, PathType.CatmullRom)
                     .SetEase(Ease.InQuad)
            );

            // Fade out in the second half of the movement
            seq.Insert(
                _scaleInDuration + moveDuration * 0.4f,
                DOTween.ToAlpha(() => popup.color, c => popup.color = c, 0f, moveDuration * 0.6f)
                       .SetTarget(popup.rectTransform)
            );

            seq.OnComplete(() => popup.gameObject.SetActive(false));
        }

        /// <summary>
        /// Original straight-up float with scale punch and fade-out fallback.
        /// Used when _scoreCounterTarget is not assigned.
        /// </summary>
        private void AnimateStraight(TextMeshProUGUI popup, Vector2 spawnLocal, float scale)
        {
            Vector2 endPos = spawnLocal + Vector2.up * _floatDistance;

            Sequence seq = DOTween.Sequence().SetTarget(popup.rectTransform);

            // Scale punch
            seq.Append(
                popup.rectTransform.DOScale(Vector3.one * scale, _scaleInDuration)
                     .SetEase(Ease.OutBack)
            );

            // Float upward
            float moveDuration = _duration - _scaleInDuration;
            seq.Append(
                popup.rectTransform.DOAnchorPos(endPos, moveDuration)
                     .SetEase(Ease.OutQuad)
            );

            // Fade out in the second half
            seq.Insert(
                _scaleInDuration + moveDuration * 0.5f,
                DOTween.ToAlpha(() => popup.color, c => popup.color = c, 0f, moveDuration * 0.5f)
                       .SetTarget(popup.rectTransform)
            );

            seq.OnComplete(() => popup.gameObject.SetActive(false));
        }

        // -----------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------

        /// <summary>
        /// Returns the color tier that corresponds to the given point value.
        /// </summary>
        private Color ScoreToColor(int points)
        {
            if (points >= 200) return _colorTier3;
            if (points >= 100) return _colorTier2;
            if (points >= 50)  return _colorTier1;
            return _colorTier0;
        }

        /// <summary>
        /// Converts a world-space position to local anchoredPosition within _popupContainer.
        /// </summary>
        private Vector2 ScreenToLocalPoint(Vector3 worldPos)
        {
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _popupContainer, screenPos, null, out Vector2 local);
            return local;
        }
    }
}
