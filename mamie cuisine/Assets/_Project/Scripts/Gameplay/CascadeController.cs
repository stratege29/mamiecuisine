using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Orchestrates the match-destroy-gravity-spawn cascade loop.
    /// After tiles are swapped or special tiles activated, CascadeController:
    /// 1. Detects all matches
    /// 2. Destroys matched tiles with animation
    /// 3. Applies gravity (tiles fall)
    /// 4. Spawns new tiles
    /// 5. Re-scans for new matches → repeats until stable
    ///
    /// Tracks cascade multiplier for bonuses (budget time extensions).
    /// </summary>
    public class CascadeController
    {
        private readonly GridData _gridData;
        private readonly GridView _gridView;
        private readonly TilePoolManager _poolManager;
        private readonly GravitySystem _gravitySystem;

        private const int MAX_CASCADE_LOOPS = 20; // Safety limit to prevent infinite loops
        private const float DESTROY_ANIMATION_DURATION = 0.15f; // Time for matched tiles to "pop"

        /// <summary>
        /// The cascade multiplier for the most recent ProcessCascades call.
        /// x1 = initial match, x2 = first cascade, x3 = second cascade, etc.
        /// Used to calculate time bonuses for the budget system.
        /// </summary>
        public int LastCascadeMultiplier { get; private set; }

        /// <summary>
        /// Event fired when tiles are destroyed.
        /// Parameters: (matched tiles list, match type, cascade multiplier)
        /// </summary>
        public System.Action<List<Match>, int> OnTilesDestroyed;

        /// <summary>
        /// Event fired when all cascades complete.
        /// Parameters: (total cascade count)
        /// </summary>
        public System.Action<int> OnCascadeComplete;

        public CascadeController(GridData gridData, GridView gridView, TilePoolManager poolManager, GravitySystem gravitySystem)
        {
            _gridData = gridData;
            _gridView = gridView;
            _poolManager = poolManager;
            _gravitySystem = gravitySystem;
            LastCascadeMultiplier = 0;
        }

        /// <summary>
        /// Main entry point: Process all cascades until grid is stable.
        /// Returns a coroutine that completes when all cascades finish.
        /// </summary>
        public IEnumerator ProcessCascades()
        {
            int cascadeCount = 0;
            LastCascadeMultiplier = 0;

            // Loop: detect matches → destroy → gravity → spawn → repeat
            while (cascadeCount < MAX_CASCADE_LOOPS)
            {
                // 1. Find all matches
                var matches = MatchDetector.FindAllMatches(_gridData);

                if (matches == null || matches.Count == 0)
                {
                    // No more matches, cascade complete
                    break;
                }

                cascadeCount++;
                LastCascadeMultiplier = cascadeCount;

                // 2. Destroy matched tiles
                yield return DestroyMatches(matches, cascadeCount);

                // 3. Apply gravity (tiles fall + new tiles spawn)
                if (_gravitySystem.HasEmptyCells())
                {
                    yield return _gravitySystem.ApplyGravity();
                }

                // Small delay between cascade iterations for visual clarity
                yield return new WaitForSeconds(0.1f);
            }

            // Safety check: warn if we hit the max cascade limit
            if (cascadeCount >= MAX_CASCADE_LOOPS)
            {
                Debug.LogWarning($"[CascadeController] Reached max cascade limit ({MAX_CASCADE_LOOPS}). Stopping to prevent infinite loop.");
            }

            // Notify listeners that cascades are complete
            OnCascadeComplete?.Invoke(cascadeCount);
        }

        /// <summary>
        /// Destroys all matched tiles with animation.
        /// Fires OnTilesDestroyed event for each match group.
        /// </summary>
        private IEnumerator DestroyMatches(List<Match> matches, int cascadeMultiplier)
        {
            var allTilesToDestroy = new HashSet<Core.IMatchable>();

            // Collect all unique tiles to destroy (tiles may appear in multiple overlapping matches)
            foreach (var match in matches)
            {
                foreach (var tile in match.Tiles)
                {
                    if (tile != null && tile.CanMatch())
                    {
                        allTilesToDestroy.Add(tile);
                    }
                }
            }

            // Mark all tiles as matched
            foreach (var tile in allTilesToDestroy)
            {
                tile.IsMatched = true;
            }

            // Fire event for collection/scoring systems
            OnTilesDestroyed?.Invoke(matches, cascadeMultiplier);

            // Animate destruction of all tiles simultaneously.
            // Views are returned to the pool AFTER the animation completes
            // to avoid killing tweens prematurely (OnReturnToPool calls KillAllTweens).
            var viewsToRelease = new List<TileView>();
            bool hasAnimations = false;

            foreach (var tile in allTilesToDestroy)
            {
                var view = _gridView.GetTileViewAt(tile.GridPosition);
                if (view != null)
                {
                    // Start destroy animation (fire-and-forget)
                    view.AnimateDestroy(DESTROY_ANIMATION_DURATION);
                    hasAnimations = true;

                    // Remove from grid data and view mapping immediately
                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                    _gridView.RemoveTileViewAt(tile.GridPosition);

                    // Defer pool return until animation finishes
                    viewsToRelease.Add(view);
                }
                else
                {
                    // No view found but tile data exists — clear data to prevent
                    // permanent invisible tiles that block gravity from filling the cell
                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                }
            }

            // Wait for all destroy animations to complete
            if (hasAnimations)
            {
                yield return new WaitForSeconds(DESTROY_ANIMATION_DURATION);
            }

            // Now safe to return views to pool
            foreach (var view in viewsToRelease)
            {
                _poolManager.ReleaseTile(view);
            }
        }

        /// <summary>
        /// Immediately processes a single match without cascading.
        /// Used for special tile activations that should not trigger cascades.
        /// </summary>
        public IEnumerator DestroyTilesAt(List<Vector2Int> positions)
        {
            var viewsToRelease = new List<TileView>();
            bool hasAnimations = false;

            foreach (var pos in positions)
            {
                if (!_gridData.IsValidPosition(pos)) continue;

                var tile = _gridData.GetTile(pos.x, pos.y);
                if (tile == null) continue;

                var view = _gridView.GetTileViewAt(pos);
                if (view != null)
                {
                    view.AnimateDestroy(DESTROY_ANIMATION_DURATION);
                    hasAnimations = true;

                    _gridData.ClearTile(pos.x, pos.y);
                    _gridView.RemoveTileViewAt(pos);
                    viewsToRelease.Add(view);
                }
            }

            if (hasAnimations)
            {
                yield return new WaitForSeconds(DESTROY_ANIMATION_DURATION);
            }

            foreach (var view in viewsToRelease)
            {
                _poolManager.ReleaseTile(view);
            }

            // Apply gravity after destruction
            if (_gravitySystem.HasEmptyCells())
            {
                yield return _gravitySystem.ApplyGravity();
            }
        }

        /// <summary>
        /// Returns the time bonus (in seconds) for the given cascade multiplier.
        /// x2 → +2s, x3 → +4s, x5+ → +8s
        /// </summary>
        public static int GetTimeBonusForCascade(int cascadeMultiplier)
        {
            if (cascadeMultiplier <= 1) return 0; // x1 = initial match, no bonus
            if (cascadeMultiplier == 2) return 2;  // x2 → +2s
            if (cascadeMultiplier == 3) return 4;  // x3 → +4s
            if (cascadeMultiplier == 4) return 6;  // x4 → +6s
            return 8; // x5+ → +8s
        }
    }
}
