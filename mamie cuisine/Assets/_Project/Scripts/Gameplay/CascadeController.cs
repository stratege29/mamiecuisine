using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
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
        /// Destroys all matched tiles with animation. Creates special tiles from
        /// Match4/Match5/MatchL patterns. Activates existing SpecialTiles caught
        /// in the destruction set (chain reactions).
        /// Fires OnTilesDestroyed event for scoring/collection.
        /// </summary>
        private IEnumerator DestroyMatches(List<Match> matches, int cascadeMultiplier)
        {
            // --- Phase 1: Identify which matches create special tiles ---
            // Pre-allocate with expected capacity to avoid repeated resizing on budget phones
            var specialCreations = new List<SpecialTileCreation>(4);
            var specialPositions = new HashSet<Vector2Int>();

            foreach (var match in matches)
            {
                if (SpecialTileFactory.MatchCreatesSpecial(match.Type))
                {
                    var special = SpecialTileFactory.CreateFromMatch(match);
                    if (special != null)
                    {
                        var creation = new SpecialTileCreation
                        {
                            Special = special,
                            Position = match.SpecialTilePosition
                        };
                        specialCreations.Add(creation);
                        specialPositions.Add(match.SpecialTilePosition);
                    }
                }
            }

            // --- Phase 2: Collect all tiles to destroy, EXCLUDING special creation positions ---
            var allTilesToDestroy = new HashSet<IMatchable>();
            var destroyPositions = new HashSet<Vector2Int>();

            foreach (var match in matches)
            {
                foreach (var tile in match.Tiles)
                {
                    if (tile == null) continue;

                    // Only include tiles that can match (normal tiles)
                    // OR tiles that are SpecialTiles (for chain activation)
                    if (!tile.CanMatch() && !(tile is SpecialTile)) continue;

                    // Skip the position where a new special tile will be placed
                    if (specialPositions.Contains(tile.GridPosition)) continue;

                    allTilesToDestroy.Add(tile);
                    destroyPositions.Add(tile.GridPosition);
                }
            }

            // --- Phase 3: Activate any existing SpecialTiles caught in the destruction set ---
            // When a SpecialTile is destroyed (e.g., caught in a match's destruction area),
            // it activates and adds its affected positions to the destruction set.
            // Use a snapshot list to avoid modifying the set during iteration.
            var specialsToActivate = new List<SpecialTile>(4);
            foreach (var tile in allTilesToDestroy)
            {
                if (tile is SpecialTile existingSpecial)
                {
                    specialsToActivate.Add(existingSpecial);
                }
            }

            // Process chain activations — activated specials may hit other specials
            var processedSpecials = new HashSet<Vector2Int>();
            var activationQueue = new Queue<SpecialTile>(specialsToActivate);

            while (activationQueue.Count > 0)
            {
                var special = activationQueue.Dequeue();
                var pos = special.GridPosition;

                // Skip if already processed (prevents infinite loops)
                if (!processedSpecials.Add(pos)) continue;

                // Get all positions affected by this special tile's activation
                var affected = SpecialTileActivator.GetAffectedPositions(
                    _gridData, special.SpecialType, pos, special.IsHorizontal);

                // Publish activation event for VFX/SFX
                GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
                {
                    PowerUpType = SpecialTileFactory.GetSpecialName(special.SpecialType),
                    Position = pos,
                    AffectedPositions = affected,
                    IsMegaCombo = false
                });

                // Add affected tiles to the destruction set
                foreach (var affectedPos in affected)
                {
                    // Don't destroy positions reserved for new special tile creation
                    if (specialPositions.Contains(affectedPos)) continue;
                    if (!_gridData.IsValidPosition(affectedPos)) continue;

                    var affectedTile = _gridData.GetTile(affectedPos.x, affectedPos.y);
                    if (affectedTile == null) continue;

                    if (allTilesToDestroy.Add(affectedTile))
                    {
                        destroyPositions.Add(affectedPos);

                        // If the affected tile is itself a SpecialTile, queue it for chain activation
                        if (affectedTile is SpecialTile chainSpecial)
                        {
                            activationQueue.Enqueue(chainSpecial);
                        }
                    }
                }
            }

            // --- Phase 4: Mark and fire events ---
            foreach (var tile in allTilesToDestroy)
            {
                tile.IsMatched = true;
            }

            // Fire event for collection/scoring systems
            OnTilesDestroyed?.Invoke(matches, cascadeMultiplier);

            // --- Phase 5: Animate destruction ---
            var viewsToRelease = new List<TileView>(allTilesToDestroy.Count);
            bool hasAnimations = false;

            foreach (var tile in allTilesToDestroy)
            {
                var view = _gridView.GetTileViewAt(tile.GridPosition);
                if (view != null)
                {
                    view.AnimateDestroy(DESTROY_ANIMATION_DURATION);
                    hasAnimations = true;

                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                    _gridView.RemoveTileViewAt(tile.GridPosition);

                    viewsToRelease.Add(view);
                }
                else
                {
                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                }
            }

            // Also clear the grid data at special creation positions
            // (the old tile is being replaced, not kept)
            foreach (var creation in specialCreations)
            {
                var existingView = _gridView.GetTileViewAt(creation.Position);
                if (existingView != null)
                {
                    existingView.AnimateDestroy(DESTROY_ANIMATION_DURATION);
                    hasAnimations = true;

                    _gridView.RemoveTileViewAt(creation.Position);
                    viewsToRelease.Add(existingView);
                }
                _gridData.ClearTile(creation.Position.x, creation.Position.y);
            }

            // Wait for all destroy animations to complete
            if (hasAnimations)
            {
                yield return new WaitForSeconds(DESTROY_ANIMATION_DURATION);
            }

            // Return views to pool after animation completes
            foreach (var view in viewsToRelease)
            {
                _poolManager.ReleaseTile(view);
            }

            // --- Phase 6: Place new SpecialTiles on the grid and create their views ---
            foreach (var creation in specialCreations)
            {
                // Place the SpecialTile in grid data
                _gridData.SetTile(creation.Position.x, creation.Position.y, creation.Special);

                // Create a visual representation using a companion Tile with the special TileType
                CreateSpecialTileView(creation.Special, creation.Position);

                // Publish creation event for VFX/SFX
                GameEvents.Publish(new GameEvents.SpecialTileCreatedEvent
                {
                    SpecialType = SpecialTileFactory.GetSpecialName(creation.Special.SpecialType),
                    Position = creation.Position,
                    IsHorizontal = creation.Special.IsHorizontal
                });

                Debug.Log($"[CascadeController] Created {creation.Special.SpecialType} at ({creation.Position.x},{creation.Position.y})");
            }
        }

        /// <summary>
        /// Creates a TileView for a newly placed SpecialTile on the grid.
        /// Uses a companion Tile object with the matching TileType enum for visual display,
        /// since TileView.Initialize expects a Tile, not a SpecialTile.
        /// </summary>
        private void CreateSpecialTileView(SpecialTile special, Vector2Int position)
        {
            TileType visualType = SpecialTileFactory.GetTileTypeForSpecial(special.SpecialType);
            var companionTile = new Tile(visualType, position);

            var view = _poolManager.GetTile();
            Color color = TileTypeHelper.GetColorForType(visualType);
            view.Initialize(companionTile, color, _gridView.CellSize);
            _gridView.AssignSprite(view, visualType);
            view.SetWorldPosition(_gridView.GridToWorldPosition(position));
            view.gameObject.name = $"Tile_{visualType}_{position.x}_{position.y}";

            _gridView.SetTileViewAt(position, view);

            // Mark the view as a special tile for OutlinePulse idle animation
            view.SetAsSpecialTile(true);

            // Spawn animation: scale in with a pop
            view.PlayStaggeredSpawn(0);
        }

        /// <summary>
        /// Internal struct for tracking pending special tile creations.
        /// Used during DestroyMatches to defer placement until after destruction animations.
        /// </summary>
        private struct SpecialTileCreation
        {
            public SpecialTile Special;
            public Vector2Int Position;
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
