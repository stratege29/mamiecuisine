using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Dynamic resolver for tutorial filler spotlight targets.
    /// Maps IDs like "Filler_Charbon", "Filler_Maggi", etc. to the screen position
    /// of an actual filler tile on the kitchen grid, creating a proxy RectTransform
    /// on this canvas so the SpotlightController can focus on it.
    ///
    /// Attach to the Tutorial_Canvas. Registers itself with
    /// <see cref="SpotlightTargetRegistry.DynamicResolver"/> at Awake.
    /// </summary>
    public class TutorialFillerTargetProvider : MonoBehaviour
    {
        private const string FILLER_PREFIX = "Filler_";

        private RectTransform _canvasRect;
        private Canvas _canvas;
        private GridView _kitchenGridView;

        // Reused proxy RectTransform (one per ID, created on demand)
        private readonly System.Collections.Generic.Dictionary<string, RectTransform> _proxies
            = new System.Collections.Generic.Dictionary<string, RectTransform>();

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;

            SpotlightTargetRegistry.DynamicResolver = ResolveTarget;
        }

        private void OnDestroy()
        {
            if (SpotlightTargetRegistry.DynamicResolver == (System.Func<string, RectTransform>)ResolveTarget)
                SpotlightTargetRegistry.DynamicResolver = null;
        }

        /// <summary>
        /// Called by <see cref="SpotlightTargetRegistry.Get"/> when an unknown ID is queried.
        /// For IDs starting with "Filler_", looks up the corresponding filler tile on
        /// the kitchen grid and returns a proxy RectTransform positioned over it.
        /// </summary>
        private RectTransform ResolveTarget(string id)
        {
            Debug.Log($"[TutorialFillerTarget] ResolveTarget('{id}') called");

            if (string.IsNullOrEmpty(id) || !id.StartsWith(FILLER_PREFIX))
                return null;

            string fillerName = id.Substring(FILLER_PREFIX.Length);
            if (!System.Enum.TryParse<TileType>(fillerName, out var fillerType))
            {
                Debug.LogWarning($"[TutorialFillerTarget] Unknown filler type: {fillerName}");
                return null;
            }

            // Find the kitchen grid view (lazy — only once it exists)
            if (_kitchenGridView == null)
                _kitchenGridView = FindKitchenGridView();

            if (_kitchenGridView == null)
            {
                Debug.LogWarning("[TutorialFillerTarget] No kitchen GridView found in scene.");
                return null;
            }

            // Find a tile of the requested filler type
            TileView tile = null;
            foreach (var v in _kitchenGridView.AllTileViews)
            {
                if (v != null && v.TileType == fillerType)
                {
                    tile = v;
                    break;
                }
            }

            if (tile == null)
            {
                Debug.LogWarning($"[TutorialFillerTarget] No {fillerType} tile found on kitchen grid.");
                return null;
            }

            // Get or create the proxy for this ID
            if (!_proxies.TryGetValue(id, out var proxy) || proxy == null)
            {
                var go = new GameObject($"Proxy_{id}");
                go.transform.SetParent(transform, false);
                proxy = go.AddComponent<RectTransform>();
                proxy.sizeDelta = new Vector2(140f, 140f);
                proxy.pivot = new Vector2(0.5f, 0.5f);
                proxy.anchorMin = new Vector2(0.5f, 0.5f);
                proxy.anchorMax = new Vector2(0.5f, 0.5f);
                _proxies[id] = proxy;
            }

            // Convert the tile's world position to the canvas local space
            Camera cam = Camera.main;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, tile.transform.position);

            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect, screenPoint,
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                out localPoint))
            {
                proxy.anchoredPosition = localPoint;
            }

            return proxy;
        }

        /// <summary>
        /// Finds the kitchen GridView in the scene (including inactive objects).
        /// Kitchen section is identified by being under a GameObject named "KitchenSection".
        /// </summary>
        private static GridView FindKitchenGridView()
        {
            var allGrids = Resources.FindObjectsOfTypeAll<GridView>();
            foreach (var g in allGrids)
            {
                // Prefer one under KitchenSection
                var t = g.transform;
                while (t != null)
                {
                    if (t.name == "KitchenSection" || t.name.Contains("Kitchen"))
                        return g;
                    t = t.parent;
                }
            }
            // Fallback: any grid view
            return allGrids.Length > 0 ? allGrids[0] : null;
        }
    }
}
