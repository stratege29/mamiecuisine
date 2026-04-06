using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Centralized tick system that distributes Update() callbacks at varying frequencies.
    /// Instead of each manager implementing its own Update() at 60 FPS, managers register
    /// callbacks at the frequency they actually need (e.g., UI score display at 10 FPS,
    /// timers at 1 Hz). This reduces total Update() overhead on budget phones.
    ///
    /// A single Update() call dispatches registered callbacks based on frame count modulo.
    /// Time-based ticks (HalfSecond, OneSecond) use unscaled time for pause-safety.
    ///
    /// Usage:
    ///   UpdateOptimizer.Instance.Register(TickRate.Every5Frames, UpdateScoreDisplay);
    ///   UpdateOptimizer.Instance.Unregister(TickRate.Every5Frames, UpdateScoreDisplay);
    /// </summary>
    public class UpdateOptimizer : MonoBehaviour
    {
        #region Singleton (Scene-Persistent)

        private static UpdateOptimizer _instance;

        /// <summary>
        /// Gets the singleton instance. Auto-creates if none exists.
        /// </summary>
        public static UpdateOptimizer Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<UpdateOptimizer>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[UpdateOptimizer]");
                        _instance = go.AddComponent<UpdateOptimizer>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Returns true if an instance currently exists.
        /// </summary>
        public static bool HasInstance => _instance != null;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Tick Rate Enum

        /// <summary>
        /// Tick frequency options for registered callbacks.
        /// Lower frequencies reduce CPU overhead for non-critical updates.
        /// </summary>
        public enum TickRate
        {
            /// <summary>Called every frame (60 Hz at target). Use sparingly.</summary>
            EveryFrame = 1,

            /// <summary>Called every 2 frames (30 Hz). Good for smooth UI animations.</summary>
            Every2Frames = 2,

            /// <summary>Called every 5 frames (12 Hz). Good for UI text updates.</summary>
            Every5Frames = 5,

            /// <summary>Called every 10 frames (6 Hz). Good for non-critical status checks.</summary>
            Every10Frames = 10,

            /// <summary>Called every ~0.5 seconds. Time-based, not frame-based.</summary>
            HalfSecond = 100,

            /// <summary>Called every ~1.0 second. Time-based, not frame-based.</summary>
            OneSecond = 101
        }

        #endregion

        #region Fields

        // Frame-based tick groups (keyed by TickRate frame interval)
        private readonly Dictionary<int, List<Action>> _frameTicks = new()
        {
            { 1, new List<Action>(16) },
            { 2, new List<Action>(8) },
            { 5, new List<Action>(8) },
            { 10, new List<Action>(8) }
        };

        // Time-based tick groups
        private readonly List<Action> _halfSecondTicks = new List<Action>(8);
        private readonly List<Action> _oneSecondTicks = new List<Action>(8);

        // Timing accumulators for time-based ticks
        private float _halfSecondTimer;
        private float _oneSecondTimer;

        // Frame counter
        private int _frameCount;

        // Temp list for safe iteration during dispatch
        private readonly List<Action> _dispatchBuffer = new List<Action>(16);

        #endregion

        #region Properties

        /// <summary>
        /// Total number of registered callbacks across all tick rates.
        /// </summary>
        public int TotalRegisteredCallbacks
        {
            get
            {
                int count = 0;
                foreach (var kvp in _frameTicks)
                    count += kvp.Value.Count;
                count += _halfSecondTicks.Count;
                count += _oneSecondTicks.Count;
                return count;
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Registers a callback to be called at the specified tick rate.
        /// The callback receives no parameters; use closures or member references for state.
        /// </summary>
        /// <param name="rate">How often the callback should fire.</param>
        /// <param name="callback">The method to call.</param>
        public void Register(TickRate rate, Action callback)
        {
            if (callback == null) return;

            var list = GetListForRate(rate);
            if (list != null && !list.Contains(callback))
            {
                list.Add(callback);
            }
        }

        /// <summary>
        /// Unregisters a previously registered callback. Must match the exact delegate reference.
        /// </summary>
        /// <param name="rate">The tick rate the callback was registered with.</param>
        /// <param name="callback">The method to remove.</param>
        public void Unregister(TickRate rate, Action callback)
        {
            if (callback == null) return;

            var list = GetListForRate(rate);
            list?.Remove(callback);
        }

        /// <summary>
        /// Removes all registered callbacks. Call during major state resets.
        /// </summary>
        public void ClearAll()
        {
            foreach (var kvp in _frameTicks)
                kvp.Value.Clear();
            _halfSecondTicks.Clear();
            _oneSecondTicks.Clear();
        }

        #endregion

        #region Unity Lifecycle

        private void Update()
        {
            _frameCount++;
            float dt = Time.unscaledDeltaTime;

            // Dispatch frame-based ticks
            foreach (var kvp in _frameTicks)
            {
                int interval = kvp.Key;
                if (_frameCount % interval == 0)
                {
                    DispatchSafe(kvp.Value);
                }
            }

            // Dispatch time-based ticks
            _halfSecondTimer += dt;
            if (_halfSecondTimer >= 0.5f)
            {
                _halfSecondTimer -= 0.5f;
                DispatchSafe(_halfSecondTicks);
            }

            _oneSecondTimer += dt;
            if (_oneSecondTimer >= 1.0f)
            {
                _oneSecondTimer -= 1.0f;
                DispatchSafe(_oneSecondTicks);
            }
        }

        #endregion

        #region Private Helpers

        private List<Action> GetListForRate(TickRate rate)
        {
            switch (rate)
            {
                case TickRate.EveryFrame:
                    return _frameTicks[1];
                case TickRate.Every2Frames:
                    return _frameTicks[2];
                case TickRate.Every5Frames:
                    return _frameTicks[5];
                case TickRate.Every10Frames:
                    return _frameTicks[10];
                case TickRate.HalfSecond:
                    return _halfSecondTicks;
                case TickRate.OneSecond:
                    return _oneSecondTicks;
                default:
                    Debug.LogWarning($"[UpdateOptimizer] Unknown TickRate: {rate}");
                    return null;
            }
        }

        /// <summary>
        /// Dispatches callbacks using a buffer copy to allow safe modification
        /// of the source list during iteration (e.g., unregistering in a callback).
        /// </summary>
        private void DispatchSafe(List<Action> callbacks)
        {
            if (callbacks.Count == 0) return;

            _dispatchBuffer.Clear();
            _dispatchBuffer.AddRange(callbacks);

            for (int i = 0; i < _dispatchBuffer.Count; i++)
            {
                try
                {
                    _dispatchBuffer[i]?.Invoke();
                }
                catch (Exception e)
                {
                    Debug.LogError(
                        $"[UpdateOptimizer] Exception in tick callback: {e.Message}\n{e.StackTrace}");
                }
            }
        }

        #endregion

        #region Editor Support

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _instance = null;
        }
#endif

        #endregion
    }
}
