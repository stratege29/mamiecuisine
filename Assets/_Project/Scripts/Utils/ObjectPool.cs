using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Generic object pool for MonoBehaviour-based prefabs.
    /// Eliminates Instantiate/Destroy calls during gameplay to avoid GC spikes.
    ///
    /// Features:
    /// - Prewarm support (pre-instantiate objects on creation)
    /// - Auto-grow when pool is empty (with optional warning)
    /// - Parent Transform support for scene hierarchy organization
    /// - Active object tracking for bulk release
    ///
    /// Usage:
    ///   var pool = new ObjectPool&lt;TileView&gt;(tilePrefab, initialSize: 56, parent: gridContainer);
    ///   TileView tile = pool.Get();
    ///   pool.Release(tile);
    /// </summary>
    /// <typeparam name="T">MonoBehaviour type to pool.</typeparam>
    public class ObjectPool<T> where T : MonoBehaviour
    {
        #region Fields

        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _available;
        private readonly HashSet<T> _active;
        private readonly bool _warnOnGrow;

        #endregion

        #region Properties

        /// <summary>
        /// Number of objects currently available in the pool (inactive).
        /// </summary>
        public int AvailableCount => _available.Count;

        /// <summary>
        /// Number of objects currently in use (active in the scene).
        /// </summary>
        public int ActiveCount => _active.Count;

        /// <summary>
        /// Total number of objects managed by this pool (available + active).
        /// </summary>
        public int TotalCount => _available.Count + _active.Count;

        #endregion

        #region Constructor

        /// <summary>
        /// Creates a new object pool and pre-instantiates the specified number of objects.
        /// </summary>
        /// <param name="prefab">The prefab to instantiate. Must have component T.</param>
        /// <param name="initialSize">Number of objects to pre-instantiate (prewarm).</param>
        /// <param name="parent">Optional parent Transform for instantiated objects. Keeps hierarchy clean.</param>
        /// <param name="warnOnGrow">If true, logs a warning when the pool auto-grows beyond initial size.</param>
        public ObjectPool(T prefab, int initialSize = 10, Transform parent = null, bool warnOnGrow = false)
        {
            _prefab = prefab;
            _parent = parent;
            _warnOnGrow = warnOnGrow;
            _available = new Stack<T>(initialSize);
            _active = new HashSet<T>();

            Prewarm(initialSize);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets an object from the pool. If the pool is empty, a new object is created (auto-grow).
        /// The returned object is activated and positioned at (0,0,0) local coordinates.
        /// </summary>
        /// <returns>An active, ready-to-use instance of T.</returns>
        public T Get()
        {
            T item;

            if (_available.Count > 0)
            {
                item = _available.Pop();

                // Handle destroyed objects (e.g., scene unload)
                if (item == null)
                {
                    item = CreateNewInstance();
                }
            }
            else
            {
                if (_warnOnGrow)
                {
                    Debug.LogWarning(
                        $"[ObjectPool<{typeof(T).Name}>] Pool exhausted, auto-growing. " +
                        $"Consider increasing initial size (current total: {TotalCount}).");
                }

                item = CreateNewInstance();
            }

            item.gameObject.SetActive(true);
            _active.Add(item);

            return item;
        }

        /// <summary>
        /// Gets an object from the pool and sets its position and rotation.
        /// </summary>
        /// <param name="position">World position for the object.</param>
        /// <param name="rotation">World rotation for the object.</param>
        /// <returns>An active, positioned instance of T.</returns>
        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = Get();
            item.transform.SetPositionAndRotation(position, rotation);
            return item;
        }

        /// <summary>
        /// Returns an object to the pool. The object is deactivated and made available for reuse.
        /// </summary>
        /// <param name="item">The object to return. Must have been obtained via Get().</param>
        public void Release(T item)
        {
            if (item == null)
            {
                Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Attempted to release a null object.");
                return;
            }

            if (!_active.Remove(item))
            {
                Debug.LogWarning(
                    $"[ObjectPool<{typeof(T).Name}>] Attempted to release an object " +
                    "that was not obtained from this pool or was already released.");
                return;
            }

            item.gameObject.SetActive(false);

            if (_parent != null)
            {
                item.transform.SetParent(_parent);
            }

            _available.Push(item);
        }

        /// <summary>
        /// Returns all active objects to the pool at once.
        /// Useful for level cleanup or scene transitions.
        /// </summary>
        public void ReleaseAll()
        {
            // Copy to avoid modifying the set during iteration
            var activeList = new List<T>(_active);
            foreach (var item in activeList)
            {
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    if (_parent != null)
                    {
                        item.transform.SetParent(_parent);
                    }
                    _available.Push(item);
                }
            }
            _active.Clear();
        }

        /// <summary>
        /// Pre-instantiates additional objects and adds them to the pool.
        /// Call this during loading screens to avoid runtime allocation.
        /// </summary>
        /// <param name="count">Number of additional objects to create.</param>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = CreateNewInstance();
                item.gameObject.SetActive(false);
                _available.Push(item);
            }
        }

        /// <summary>
        /// Destroys all pooled objects (both available and active).
        /// Call this when the pool is no longer needed to free memory.
        /// After calling this, the pool should not be used again.
        /// </summary>
        public void Dispose()
        {
            foreach (var item in _available)
            {
                if (item != null)
                {
                    Object.Destroy(item.gameObject);
                }
            }

            foreach (var item in _active)
            {
                if (item != null)
                {
                    Object.Destroy(item.gameObject);
                }
            }

            _available.Clear();
            _active.Clear();
        }

        #endregion

        #region Private Methods

        private T CreateNewInstance()
        {
            T instance = Object.Instantiate(_prefab, _parent);
            instance.gameObject.name = $"{_prefab.name} [Pooled]";
            return instance;
        }

        #endregion
    }
}
