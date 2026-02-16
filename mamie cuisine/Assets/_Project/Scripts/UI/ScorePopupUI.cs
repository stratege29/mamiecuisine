using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays floating score popup text ("+100", "+500 x3!") at match positions.
    /// Subscribes to ScorePopupEvent and animates text floating upward then fading.
    ///
    /// Sprint 10: Score feedback system.
    ///
    /// Attach to a Canvas with a pool of TextMeshProUGUI children,
    /// or use a single prefab that gets instantiated and recycled.
    /// </summary>
    public class ScorePopupUI : MonoBehaviour
    {
        [Header("Popup Settings")]
        [SerializeField] private TextMeshProUGUI _popupPrefab;
        [SerializeField] private RectTransform _popupContainer;
        [SerializeField] private int _poolSize = 5;

        [Header("Animation")]
        [SerializeField] private float _floatDistance = 80f;
        [SerializeField] private float _duration = 1.0f;
        [SerializeField] private Color _recipeMatchColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color _fillerMatchColor = new Color(0.7f, 0.7f, 0.7f);

        private TextMeshProUGUI[] _pool;
        private float[] _poolTimers;
        private Vector3[] _poolStartPositions;
        private int _nextPoolIndex;

        private Camera _mainCamera;

        private void Start()
        {
            _mainCamera = Camera.main;

            GameEvents.Subscribe<GameEvents.ScorePopupEvent>(OnScorePopup);

            // Create pool
            if (_popupPrefab != null && _popupContainer != null)
            {
                _pool = new TextMeshProUGUI[_poolSize];
                _poolTimers = new float[_poolSize];
                _poolStartPositions = new Vector3[_poolSize];

                for (int i = 0; i < _poolSize; i++)
                {
                    var popup = Instantiate(_popupPrefab, _popupContainer);
                    popup.gameObject.SetActive(false);
                    _pool[i] = popup;
                    _poolTimers[i] = -1f;
                }
            }
        }

        private void Update()
        {
            if (_pool == null) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_poolTimers[i] < 0f) continue;

                _poolTimers[i] += Time.deltaTime;
                float t = _poolTimers[i] / _duration;

                if (t >= 1f)
                {
                    _pool[i].gameObject.SetActive(false);
                    _poolTimers[i] = -1f;
                    continue;
                }

                // Float upward
                var rt = _pool[i].rectTransform;
                rt.anchoredPosition = (Vector2)_poolStartPositions[i] + Vector2.up * (_floatDistance * t);

                // Fade out in second half
                var color = _pool[i].color;
                color.a = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
                _pool[i].color = color;

                // Scale punch at start
                float scale = t < 0.1f ? 1f + (1f - t / 0.1f) * 0.3f : 1f;
                rt.localScale = Vector3.one * scale;
            }
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.ScorePopupEvent>(OnScorePopup);
        }

        private void OnScorePopup(GameEvents.ScorePopupEvent evt)
        {
            if (_pool == null || _mainCamera == null) return;

            // Convert world position to screen position
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(evt.WorldPosition);

            // Convert screen position to local canvas position
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _popupContainer, screenPos, null, out localPos);

            // Get next popup from pool
            var popup = _pool[_nextPoolIndex];
            popup.gameObject.SetActive(true);

            // Format text
            string text = $"+{evt.Points}";
            if (!string.IsNullOrEmpty(evt.MultiplierText))
                text += $" {evt.MultiplierText}";

            popup.text = text;
            popup.color = evt.IsRecipeMatch ? _recipeMatchColor : _fillerMatchColor;
            popup.rectTransform.anchoredPosition = localPos;
            popup.rectTransform.localScale = Vector3.one;

            _poolStartPositions[_nextPoolIndex] = localPos;
            _poolTimers[_nextPoolIndex] = 0f;

            _nextPoolIndex = (_nextPoolIndex + 1) % _poolSize;
        }
    }
}
