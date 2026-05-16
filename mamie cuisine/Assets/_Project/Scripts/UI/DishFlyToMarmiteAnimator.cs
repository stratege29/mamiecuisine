using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using DG.Tweening;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Spawns flying ingredient icons from the recipe match position to the marmite
    /// when a dish is produced in the kitchen. Creates a satisfying "ingredients fly
    /// into the pot" visual feedback.
    ///
    /// Place on the KitchenHud_Canvas alongside the FireGaugeUI.
    /// Reuses the FlyingIngredientIcon prefab from the market fly system.
    /// </summary>
    public class DishFlyToMarmiteAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _flyingIconPrefab;
        [SerializeField] private RectTransform _poolContainer;
        [SerializeField] [Tooltip("The marmite RectTransform to fly toward (target)")]
        private RectTransform _marmiteTarget;

        [Header("Animation Settings")]
        [SerializeField] private int _poolSize = 6;
        [SerializeField] private float _flyDuration = 0.5f;
        [SerializeField] private float _arcHeight = 120f;
        [SerializeField] private float _staggerDelay = 0.06f;
        [SerializeField] private int _iconsPerMatch = 3;

        [Header("Marmite Reaction")]
        [SerializeField] private float _marmitePunchScale = 0.3f;
        [SerializeField] private float _marmitePunchDuration = 0.3f;

        [Header("Icon Spread")]
        [SerializeField] [Tooltip("Random offset range around the match center for each icon start position")]
        private float _startSpread = 30f;

        private readonly List<FlyingIngredientIcon> _pool = new();
        private readonly Queue<FlyingIngredientIcon> _available = new();
        private Camera _mainCamera;
        private bool _poolInitialized;
        private Tween _marmitePunchTween;
        private readonly Queue<Vector3> _pendingFlyPositions = new();

        private void Awake()
        {
            // Subscribe in Awake so we never miss events due to OnEnable/OnDisable timing
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
        }

        private void Start()
        {
            _mainCamera = Camera.main;

            // Auto-create pool container if not wired (e.g. editor wiring not run)
            if (_poolContainer == null)
            {
                var containerGO = new GameObject("DishFlyIconContainer");
                _poolContainer = containerGO.AddComponent<RectTransform>();
                _poolContainer.SetParent(transform, false);
                _poolContainer.anchorMin = Vector2.zero;
                _poolContainer.anchorMax = Vector2.one;
                _poolContainer.sizeDelta = Vector2.zero;
                _poolContainer.anchoredPosition = Vector2.zero;
                Debug.Log("[DishFlyToMarmiteAnimator] Auto-created pool container.");
            }

            // Auto-find FlyingIngredientIcon prefab if not wired
            if (_flyingIconPrefab == null)
            {
                // Try to find existing pool instances from the market fly animator
                var existing = FindAnyObjectByType<FlyingIngredientIcon>(FindObjectsInactive.Include);
                if (existing != null)
                {
                    // Clone it as our prefab source
                    _flyingIconPrefab = existing.gameObject;
                    Debug.Log("[DishFlyToMarmiteAnimator] Found FlyingIngredientIcon from scene.");
                }
            }

            InitializePool();
        }

        private void OnDestroy()
        {
            _marmitePunchTween?.Kill();
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
        }

        private void InitializePool()
        {
            if (_poolInitialized) return;
            if (_poolContainer == null)
            {
                Debug.LogWarning("[DishFlyToMarmiteAnimator] _poolContainer is null!");
                return;
            }

            for (int i = 0; i < _poolSize; i++)
            {
                GameObject obj;
                if (_flyingIconPrefab != null)
                {
                    obj = Instantiate(_flyingIconPrefab, _poolContainer);
                }
                else
                {
                    // Fallback: create a simple icon with Image + CanvasGroup
                    obj = new GameObject($"DishFlyIcon_{i}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                    obj.transform.SetParent(_poolContainer, false);
                    var rt = obj.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(40f, 40f);
                    // Add the FlyingIngredientIcon component
                    obj.AddComponent<FlyingIngredientIcon>();
                }
                obj.name = $"DishFlyIcon_{i}";
                obj.SetActive(false);

                var icon = obj.GetComponent<FlyingIngredientIcon>();
                if (icon != null)
                {
                    _pool.Add(icon);
                    _available.Enqueue(icon);
                }
            }

            _poolInitialized = true;
            Debug.Log($"[DishFlyToMarmiteAnimator] Pool initialized with {_pool.Count} icons (prefab={_flyingIconPrefab != null}).");
        }

        private void OnEnable()
        {
            // Flush queued fly events that arrived while we were inactive
            while (_pendingFlyPositions.Count > 0)
            {
                SpawnFlyIcons(_pendingFlyPositions.Dequeue());
            }
        }

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (!evt.IsRecipeMatch) return;

            if (_marmiteTarget == null)
            {
                // Auto-find marmite target at runtime (FireGaugeUI exposes it)
                var fireGaugeUI = FindAnyObjectByType<FireGaugeUI>();
                if (fireGaugeUI != null)
                    _marmiteTarget = fireGaugeUI.MarmiteTarget;

                if (_marmiteTarget == null) return;
            }

            // Can't StartCoroutine when inactive — queue for OnEnable
            if (!isActiveAndEnabled)
            {
                _pendingFlyPositions.Enqueue(evt.WorldCenter);
                return;
            }

            SpawnFlyIcons(evt.WorldCenter);
        }

        private void SpawnFlyIcons(Vector3 worldCenter)
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    Debug.LogWarning("[DishFlyToMarmiteAnimator] No main camera!");
                    return;
                }
            }

            if (!_poolInitialized)
                InitializePool();

            // Convert match world position to canvas local position
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldCenter);

            // For Screen Space - Overlay canvas, pass null camera
            Canvas rootCanvas = _poolContainer.GetComponentInParent<Canvas>();
            Camera canvasCamera = null;
            if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                canvasCamera = rootCanvas.worldCamera;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _poolContainer, screenPos, canvasCamera, out Vector2 startCenter);

            // Get marmite target position in canvas local space
            Vector2 endPos = GetMarmiteLocalPosition(canvasCamera);

            Debug.Log($"[DishFlyToMarmiteAnimator] Screen={screenPos}, Start={startCenter}, End={endPos}");

            for (int i = 0; i < _iconsPerMatch; i++)
            {
                // Add slight random offset to each icon's start position
                Vector2 offset = new Vector2(
                    Random.Range(-_startSpread, _startSpread),
                    Random.Range(-_startSpread, _startSpread));
                Vector2 startPos = startCenter + offset;

                StartCoroutine(SpawnSingleIconDelayed(startPos, endPos, i * _staggerDelay, i == _iconsPerMatch - 1));
            }
        }

        private IEnumerator SpawnSingleIconDelayed(Vector2 startPos, Vector2 endPos,
            float delay, bool isLastIcon)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            var icon = GetFromPool();
            if (icon == null) yield break;

            // Golden/warm color for dish production feel
            icon.Setup(null, new Color(1f, 0.85f, 0.3f, 1f));
            icon.GetComponent<RectTransform>().anchoredPosition = startPos;

            yield return icon.AnimateFlyTo(startPos, endPos, _flyDuration, _arcHeight);

            ReturnToPool(icon);

            // Punch marmite on last icon arrival
            if (isLastIcon)
                PunchMarmite();
        }

        private void PunchMarmite()
        {
            if (_marmiteTarget == null) return;

            _marmitePunchTween?.Kill();
            // Reset to the 1.5x base scale before punching
            _marmiteTarget.localScale = Vector3.one * 1.5f;
            _marmitePunchTween = _marmiteTarget.DOPunchScale(
                Vector3.one * _marmitePunchScale,
                _marmitePunchDuration,
                6, 0.5f)
                .SetAutoKill(true);
        }

        private Vector2 GetMarmiteLocalPosition(Camera canvasCamera = null)
        {
            if (_marmiteTarget == null) return Vector2.zero;

            Vector3 worldPos = _marmiteTarget.position;
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(canvasCamera, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _poolContainer, screenPos, canvasCamera, out Vector2 localPos);

            return localPos;
        }

        private FlyingIngredientIcon GetFromPool()
        {
            if (_available.Count > 0)
                return _available.Dequeue();

            if (_poolContainer == null) return null;

            // Pool exhausted - grow by one
            GameObject obj;
            if (_flyingIconPrefab != null)
            {
                obj = Instantiate(_flyingIconPrefab, _poolContainer);
            }
            else
            {
                obj = new GameObject($"DishFlyIcon_{_pool.Count}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                obj.transform.SetParent(_poolContainer, false);
                obj.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
                obj.AddComponent<FlyingIngredientIcon>();
            }
            obj.name = $"DishFlyIcon_{_pool.Count}";
            obj.SetActive(false);

            var icon = obj.GetComponent<FlyingIngredientIcon>();
            if (icon != null)
                _pool.Add(icon);

            return icon;
        }

        private void ReturnToPool(FlyingIngredientIcon icon)
        {
            if (icon == null) return;
            icon.OnReturnToPool();
            _available.Enqueue(icon);
        }
    }
}
