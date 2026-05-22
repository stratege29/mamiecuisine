using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Manages a pool of FlyingIngredientIcon instances and orchestrates
    /// fly-to-basket animations when ingredients are collected in the Market.
    /// Place this on a Canvas (overlay) so icons render above the grid.
    /// </summary>
    public class IngredientFlyAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _flyingIconPrefab;
        [SerializeField] private RectTransform _poolContainer;
        [SerializeField] private BasketUI _basketUI;
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Animation Settings")]
        [SerializeField] private int _poolSize = 8;
        [SerializeField] private float _flyDuration = 0.45f;
        [SerializeField] private float _arcHeight = 80f;
        [SerializeField] private float _staggerDelay = 0.05f;

        private readonly List<FlyingIngredientIcon> _pool = new();
        private readonly Queue<FlyingIngredientIcon> _available = new();
        private Camera _mainCamera;
        private bool _poolInitialized;

        private void Start()
        {
            _mainCamera = Camera.main;

            // Auto-find BasketUI if not wired in Inspector. Prefer an *active* instance —
            // FindAnyObjectByType(Include) sometimes returns a dormant duplicate whose
            // Awake hasn't run, leading to NREs when GetIngredientIconTransform is called.
            if (_basketUI == null)
            {
                var active = FindFirstObjectByType<BasketUI>(FindObjectsInactive.Exclude);
                _basketUI = active != null
                    ? active
                    : FindAnyObjectByType<BasketUI>(FindObjectsInactive.Include);
            }

            InitializePool();
        }

        private void InitializePool()
        {
            if (_poolInitialized) return;

            if (_flyingIconPrefab == null)
            {
                Debug.LogWarning("[IngredientFlyAnimator] _flyingIconPrefab is null! Cannot create pool.");
                return;
            }
            if (_poolContainer == null)
            {
                Debug.LogWarning("[IngredientFlyAnimator] _poolContainer is null! Cannot create pool.");
                return;
            }

            for (int i = 0; i < _poolSize; i++)
            {
                var obj = Instantiate(_flyingIconPrefab, _poolContainer);
                obj.name = $"FlyingIcon_{i}";
                obj.SetActive(false);

                var icon = obj.GetComponent<FlyingIngredientIcon>();
                if (icon != null)
                {
                    _pool.Add(icon);
                    _available.Enqueue(icon);
                }
            }

            _poolInitialized = true;
            Debug.Log($"[IngredientFlyAnimator] Pool initialized with {_pool.Count} icons.");
        }

        /// <summary>
        /// Spawns flying icons from a world position to the basket.
        /// Called via SendMessage from MarketGameManager (FlyingIconData parameter).
        /// </summary>
        public void SpawnFlyingIcons(FlyingIconData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[IngredientFlyAnimator] SpawnFlyingIcons called with null data.");
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    Debug.LogWarning("[IngredientFlyAnimator] No main camera found.");
                    return;
                }
            }

            // Lazy init in case Start() hasn't run or pool wasn't initialized
            if (!_poolInitialized)
                InitializePool();

            Debug.Log($"[IngredientFlyAnimator] SpawnFlyingIcons: {data.IngredientName} x{data.Count} at {data.WorldPosition}");

            SpawnFlyingIconsInternal(data.IngredientName, data.WorldPosition, data.Count);
        }

        private void SpawnFlyingIconsInternal(string ingredientName, Vector3 worldPosition, int count)
        {
            if (count <= 0 || _poolContainer == null) return;

            // Get sprite for this ingredient
            TileType tileType = TileTypeHelper.FromName(ingredientName);
            string spriteKey = TileTypeHelper.GetRawSpriteKey(tileType);
            Sprite sprite = spriteKey != null && _tileSpriteConfig != null
                ? _tileSpriteConfig.GetSprite(spriteKey) : null;
            Color fallbackColor = TileTypeHelper.GetColorForType(tileType);

            // Convert world position to canvas local position
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _poolContainer, screenPos, null, out Vector2 startPos);

            // Get target position (basket row icon or fallback to container)
            Vector2 endPos = GetBasketTargetPosition(ingredientName);

            Debug.Log($"[IngredientFlyAnimator] Flying from {startPos} to {endPos}, sprite={sprite != null}, color={fallbackColor}");

            // Spawn icons with stagger
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(SpawnSingleIconDelayed(sprite, fallbackColor, startPos, endPos, i * _staggerDelay));
            }
        }

        private IEnumerator SpawnSingleIconDelayed(Sprite sprite, Color fallbackColor,
            Vector2 startPos, Vector2 endPos, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            var icon = GetFromPool();
            if (icon == null)
            {
                Debug.LogWarning("[IngredientFlyAnimator] Pool exhausted, skipping animation.");
                yield break;
            }

            icon.Setup(sprite, fallbackColor);
            icon.GetComponent<RectTransform>().anchoredPosition = startPos;

            yield return icon.AnimateFlyTo(startPos, endPos, _flyDuration, _arcHeight);

            ReturnToPool(icon);
        }

        private Vector2 GetBasketTargetPosition(string ingredientName)
        {
            if (_basketUI == null)
            {
                Debug.LogWarning("[IngredientFlyAnimator] _basketUI is null, using zero position.");
                return Vector2.zero;
            }

            // Try to get the specific ingredient row icon position
            RectTransform iconTransform = _basketUI.GetIngredientIconTransform(ingredientName);

            if (iconTransform == null)
            {
                // Row doesn't exist yet (first collection) - target the basket container
                RectTransform containerTransform = _basketUI.GetContainerTransform();
                if (containerTransform == null) return Vector2.zero;
                iconTransform = containerTransform;
            }

            // Convert icon's world position to pool container's local space
            Vector3 worldPos = iconTransform.position;
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _poolContainer, screenPos, null, out Vector2 localPos);

            return localPos;
        }

        private FlyingIngredientIcon GetFromPool()
        {
            if (_available.Count > 0)
                return _available.Dequeue();

            // Pool exhausted - grow by one
            if (_flyingIconPrefab == null || _poolContainer == null) return null;

            var obj = Instantiate(_flyingIconPrefab, _poolContainer);
            obj.name = $"FlyingIcon_{_pool.Count}";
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
