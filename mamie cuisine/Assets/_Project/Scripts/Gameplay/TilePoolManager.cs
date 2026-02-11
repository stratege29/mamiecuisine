using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages a pool of TileView instances using ObjectPool&lt;T&gt;.
    /// Auto-creates a default prefab if none is assigned.
    /// </summary>
    public class TilePoolManager : MonoBehaviour
    {
        [SerializeField] private TileView _tilePrefab;
        [SerializeField] private int _initialPoolSize = 70;

        private ObjectPool<TileView> _pool;
        private Transform _poolParent;

        public int ActiveCount => _pool?.ActiveCount ?? 0;
        public int AvailableCount => _pool?.AvailableCount ?? 0;

        /// <summary>
        /// Initializes the pool. Creates a default prefab if none is assigned.
        /// </summary>
        public void Initialize(TileView prefabOverride = null)
        {
            if (prefabOverride != null)
                _tilePrefab = prefabOverride;

            if (_tilePrefab == null)
                _tilePrefab = CreateDefaultPrefab();

            _poolParent = new GameObject("TilePool").transform;
            _poolParent.SetParent(transform);

            _pool = new ObjectPool<TileView>(_tilePrefab, _initialPoolSize, _poolParent, warnOnGrow: true);
        }

        /// <summary>
        /// Gets a TileView from the pool.
        /// </summary>
        public TileView GetTile()
        {
            return _pool.Get();
        }

        /// <summary>
        /// Returns a TileView to the pool after cleaning up its state.
        /// </summary>
        public void ReleaseTile(TileView tile)
        {
            if (tile == null) return;
            tile.OnReturnToPool();
            _pool.Release(tile);
        }

        /// <summary>
        /// Returns all active tiles to the pool.
        /// </summary>
        public void ReleaseAll()
        {
            _pool?.ReleaseAll();
        }

        /// <summary>
        /// Destroys the pool and all objects.
        /// </summary>
        public void Dispose()
        {
            _pool?.Dispose();
        }

        private TileView CreateDefaultPrefab()
        {
            var go = new GameObject("TilePrefab");
            go.AddComponent<SpriteRenderer>();
            var view = go.AddComponent<TileView>();
            go.SetActive(false);
            return view;
        }
    }
}
