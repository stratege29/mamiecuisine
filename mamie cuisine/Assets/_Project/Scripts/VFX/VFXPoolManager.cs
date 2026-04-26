using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Manages pools of ParticleSystem prefabs for zero-allocation VFX at runtime.
    /// Pre-warms instances per VFX type, auto-recycles when emission completes.
    /// Budget phone detection reduces particle counts by 50%.
    /// </summary>
    public class VFXPoolManager : Singleton<VFXPoolManager>
    {
        [Header("VFX Prefabs (assign in Inspector)")]
        [SerializeField] private ParticleSystem _matchBurstPrefab;
        [SerializeField] private ParticleSystem _cascadeSparklePrefab;
        [SerializeField] private ParticleSystem _elanLinePrefab;
        [SerializeField] private ParticleSystem _explosionPrefab;
        [SerializeField] private ParticleSystem _tornadePrefab;
        [SerializeField] private ParticleSystem _dishCompletePrefab;
        [SerializeField] private ParticleSystem _fireEmberPrefab;
        [SerializeField] private ParticleSystem _victoryConfettiPrefab;
        [SerializeField] private ParticleSystem _victoryConfettiLightPrefab;

        private readonly Dictionary<VFXType, Queue<ParticleSystem>> _pools = new();
        private readonly Dictionary<VFXType, ParticleSystem> _prefabMap = new();
        private readonly List<ActiveVFX> _activeVFX = new();
        private bool _isBudgetPhone;

        private struct ActiveVFX
        {
            public ParticleSystem System;
            public VFXType Type;
        }

        protected override void OnSingletonInitialized()
        {
            _isBudgetPhone = SystemInfo.systemMemorySize < 3072; // < 3 GB RAM

            _prefabMap[VFXType.MatchBurst] = _matchBurstPrefab;
            _prefabMap[VFXType.CascadeSparkle] = _cascadeSparklePrefab;
            _prefabMap[VFXType.ElanLine] = _elanLinePrefab;
            _prefabMap[VFXType.Explosion] = _explosionPrefab;
            _prefabMap[VFXType.Tornade] = _tornadePrefab;
            _prefabMap[VFXType.DishComplete] = _dishCompletePrefab;
            _prefabMap[VFXType.FireEmber] = _fireEmberPrefab;
            _prefabMap[VFXType.VictoryConfetti] = _victoryConfettiPrefab;
            _prefabMap[VFXType.VictoryConfettiLight] = _victoryConfettiLightPrefab;

            foreach (var kvp in _prefabMap)
            {
                if (kvp.Value != null)
                {
                    PrewarmPool(kvp.Key, kvp.Value, GameConstants.VFX_POOL_SIZE_PER_TYPE);
                    Debug.Log($"[VFXPoolManager] Pooled VFXType.{kvp.Key} ({GameConstants.VFX_POOL_SIZE_PER_TYPE} instances)");
                }
                else
                {
                    Debug.LogWarning($"[VFXPoolManager] Prefab for VFXType.{kvp.Key} is NULL — not assigned in Inspector!");
                }
            }
        }

        private void PrewarmPool(VFXType type, ParticleSystem prefab, int count)
        {
            var queue = new Queue<ParticleSystem>(count);
            for (int i = 0; i < count; i++)
            {
                var instance = Instantiate(prefab, transform);
                instance.gameObject.SetActive(false);
                instance.gameObject.name = $"VFX_{type} [Pooled]";

                if (_isBudgetPhone)
                    ApplyBudgetSettings(instance);

                queue.Enqueue(instance);
            }
            _pools[type] = queue;
        }

        /// <summary>
        /// Plays a VFX at the given world position. Returns the ParticleSystem for optional chaining.
        /// </summary>
        public ParticleSystem Play(VFXType type, Vector3 position)
        {
            if (!_pools.TryGetValue(type, out var pool))
            {
                Debug.LogError($"[VFXPoolManager] No pool for VFXType.{type}! Prefab not assigned in Inspector?");
                return null;
            }

            ParticleSystem ps;
            if (pool.Count > 0)
            {
                ps = pool.Dequeue();
                if (ps == null)
                {
                    // Object was destroyed (scene unload). Create new.
                    if (_prefabMap.TryGetValue(type, out var prefab) && prefab != null)
                        ps = CreateInstance(type, prefab);
                    else
                        return null;
                }
            }
            else
            {
                // Pool exhausted, create new instance
                if (_prefabMap.TryGetValue(type, out var prefab) && prefab != null)
                    ps = CreateInstance(type, prefab);
                else
                    return null;
            }

            ps.transform.position = position;
            ps.gameObject.SetActive(true);
            ps.Clear();
            ps.Play();

            _activeVFX.Add(new ActiveVFX { System = ps, Type = type });
            return ps;
        }

        /// <summary>
        /// Plays a VFX with custom rotation.
        /// </summary>
        public ParticleSystem Play(VFXType type, Vector3 position, Quaternion rotation)
        {
            var ps = Play(type, position);
            if (ps != null)
                ps.transform.rotation = rotation;
            return ps;
        }

        private void Update()
        {
            for (int i = _activeVFX.Count - 1; i >= 0; i--)
            {
                var active = _activeVFX[i];
                if (active.System == null)
                {
                    _activeVFX.RemoveAt(i);
                    continue;
                }

                if (!active.System.IsAlive(true))
                {
                    ReturnToPool(active.System, active.Type);
                    _activeVFX.RemoveAt(i);
                }
            }
        }

        private void ReturnToPool(ParticleSystem ps, VFXType type)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);

            if (_pools.TryGetValue(type, out var pool))
                pool.Enqueue(ps);
        }

        private ParticleSystem CreateInstance(VFXType type, ParticleSystem prefab)
        {
            var instance = Instantiate(prefab, transform);
            instance.gameObject.name = $"VFX_{type} [Pooled]";
            if (_isBudgetPhone)
                ApplyBudgetSettings(instance);
            return instance;
        }

        private static void ApplyBudgetSettings(ParticleSystem ps)
        {
            var main = ps.main;
            main.maxParticles = Mathf.RoundToInt(main.maxParticles * GameConstants.VFX_BUDGET_PARTICLE_FACTOR);

            var emission = ps.emission;
            var burst = emission.GetBurst(0);
            if (emission.burstCount > 0)
            {
                burst.count = new ParticleSystem.MinMaxCurve(
                    burst.count.constantMin * GameConstants.VFX_BUDGET_PARTICLE_FACTOR,
                    burst.count.constantMax * GameConstants.VFX_BUDGET_PARTICLE_FACTOR);
                emission.SetBurst(0, burst);
            }
        }

        /// <summary>
        /// Returns all active VFX to pools. Call on scene change.
        /// </summary>
        public void ReturnAll()
        {
            for (int i = _activeVFX.Count - 1; i >= 0; i--)
            {
                var active = _activeVFX[i];
                if (active.System != null)
                    ReturnToPool(active.System, active.Type);
            }
            _activeVFX.Clear();
        }

        /// <summary>
        /// Current total active particle count across all systems.
        /// </summary>
        public int GetActiveParticleCount()
        {
            int count = 0;
            for (int i = 0; i < _activeVFX.Count; i++)
            {
                if (_activeVFX[i].System != null)
                    count += _activeVFX[i].System.particleCount;
            }
            return count;
        }
    }

    /// <summary>
    /// Types of visual effects managed by VFXPoolManager.
    /// </summary>
    public enum VFXType
    {
        MatchBurst,
        CascadeSparkle,
        ElanLine,
        Explosion,
        Tornade,
        DishComplete,
        FireEmber,
        VictoryConfetti,
        VictoryConfettiLight
    }
}
