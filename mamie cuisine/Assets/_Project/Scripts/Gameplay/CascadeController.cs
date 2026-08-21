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
    /// Sprint 19 Optimizations:
    /// - Integrates with MatchDetector dirty-region tracking so only affected
    ///   rows/columns are scanned after each cascade iteration
    /// - Pre-allocated scratch collections reused across cascade iterations
    ///   to avoid per-iteration GC allocations
    /// - Coroutine-based to spread work across frames on budget phones
    ///
    /// Tracks cascade multiplier for bonuses (budget time extensions).
    /// </summary>
    public class CascadeController
    {
        private readonly GridData _gridData;
        private readonly GridView _gridView;
        private readonly TilePoolManager _poolManager;
        private readonly GravitySystem _gravitySystem;

        /// <summary>Exposes the gravity system for temporary config changes (e.g. disabling Caisse spawn during Louche).</summary>
        public GravitySystem Gravity => _gravitySystem;

        private const int MAX_CASCADE_LOOPS = 20; // Safety limit to prevent infinite loops

        /// <summary>
        /// Configurable cascade limit. When set to a positive value, overrides
        /// MAX_CASCADE_LOOPS. Used by kitchen phase to cap filler cascades.
        /// Set to 0 to use the default limit.
        /// </summary>
        public int CascadeLoopLimit { get; set; }
        // JuiceBurst replaces the old highlight + destroy two-phase pipeline.
        // Total wait used to be 330ms (180 highlight + 150 destroy); now 180ms.
        private static readonly float BURST_DURATION = GameConstants.MATCH_BURST_DURATION;

        /// <summary>
        /// When true, the cascade loop exits at the next iteration.
        /// Set by AbortCascades() when the market/kitchen ends mid-cascade.
        /// </summary>
        private bool _abortRequested;

        // ── Pre-allocated scratch collections (reused across cascade iterations) ──
        // Avoids allocating new List/HashSet every DestroyMatches call.
        private readonly List<SpecialTileCreation> _specialCreations = new List<SpecialTileCreation>(4);
        private readonly HashSet<Vector2Int> _specialPositions = new HashSet<Vector2Int>();
        private readonly HashSet<IMatchable> _allTilesToDestroy = new HashSet<IMatchable>();
        private readonly HashSet<Vector2Int> _destroyPositions = new HashSet<Vector2Int>();
        private readonly List<SpecialTile> _specialsToActivate = new List<SpecialTile>(4);
        private readonly HashSet<Vector2Int> _processedSpecials = new HashSet<Vector2Int>();
        private readonly Queue<SpecialTile> _activationQueue = new Queue<SpecialTile>();
        private readonly List<TileView> _viewsToRelease = new List<TileView>(32);

        // ── External activations (e.g. player swapped a normal tile against a SpecialTile) ──
        // Filled before ProcessCascades is invoked. Drained on first DestroyMatches call.
        private readonly List<SpecialTile> _externalActivations = new List<SpecialTile>(2);
        // Optional combo: when both swapped tiles are SpecialTiles. Activation uses
        // SpecialTileActivator.GetComboAffectedPositions instead of individual activation.
        private bool _hasPendingCombo;
        private SpecialTileType _comboTypeA;
        private SpecialTileType _comboTypeB;
        private Vector2Int _comboPosition;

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
        ///
        /// Integrates with MatchDetector's dirty-region tracking: after gravity
        /// drops tiles and spawns new ones, only the affected columns are marked
        /// dirty so the next FindAllMatches call is a partial scan.
        /// </summary>
        /// <summary>
        /// Requests the cascade loop to stop at the next iteration.
        /// Called when the market/kitchen ends mid-cascade (e.g., basket full).
        /// </summary>
        public void AbortCascades()
        {
            _abortRequested = true;
            Debug.Log("[CascadeController] Abort requested.");
        }

        /// <summary>
        /// Queues a SpecialTile for activation on the next ProcessCascades call.
        /// Used when the player swaps a normal tile against a SpecialTile (the swap
        /// produces no traditional match, but the special must still detonate).
        /// </summary>
        public void QueueExternalActivation(SpecialTile special)
        {
            if (special == null) return;
            _externalActivations.Add(special);
        }

        /// <summary>
        /// Queues a combo activation for two SpecialTiles swapped together.
        /// Resolved via SpecialTileActivator.GetComboAffectedPositions on next cascade.
        /// </summary>
        public void QueueComboActivation(SpecialTile a, SpecialTile b, Vector2Int position)
        {
            if (a == null || b == null) return;
            _hasPendingCombo = true;
            _comboTypeA = a.SpecialType;
            _comboTypeB = b.SpecialType;
            _comboPosition = position;
        }

        public IEnumerator ProcessCascades()
        {
            int cascadeCount = 0;
            LastCascadeMultiplier = 0;
            _abortRequested = false;

            // The initial call should scan dirty regions set by the swap.
            // Subsequent iterations will scan regions dirtied by gravity/spawn.

            // Use configurable limit if set, otherwise default
            int maxLoops = CascadeLoopLimit > 0 ? CascadeLoopLimit : MAX_CASCADE_LOOPS;

            // Loop: detect matches → destroy → gravity → spawn → repeat
            while (cascadeCount < maxLoops)
            {
                // Check if stage ended mid-cascade (e.g., basket full)
                if (_abortRequested)
                {
                    Debug.Log($"[CascadeController] Cascade aborted after {cascadeCount} iterations.");
                    break;
                }

                // 1. Find all matches (uses dirty-region tracking for efficiency)
                var matches = MatchDetector.FindAllMatches(_gridData);

                bool hasPendingExternal = _externalActivations.Count > 0 || _hasPendingCombo;
                if ((matches == null || matches.Count == 0) && !hasPendingExternal)
                {
                    // No more matches, cascade complete
                    break;
                }

                if (matches == null) matches = new List<Match>();

                cascadeCount++;
                LastCascadeMultiplier = cascadeCount;

                // 2. Destroy matched tiles — marks destroyed positions as dirty
                yield return DestroyMatches(matches, cascadeCount);

                // Check abort again after destroy (EndMarket may have been called from OnTilesDestroyed)
                if (_abortRequested)
                {
                    Debug.Log($"[CascadeController] Cascade aborted mid-destroy after {cascadeCount} iterations.");
                    break;
                }

                // 3. Apply gravity (tiles fall + new tiles spawn)
                // GravitySystem moves tiles between rows/columns; we mark all
                // affected columns dirty since tiles shift vertically.
                if (_gravitySystem.HasEmptyCells())
                {
                    // Mark all columns dirty since gravity can affect any column
                    // that had tiles destroyed. More precise tracking would require
                    // GravitySystem to report which columns changed, but marking
                    // all dirty is still faster than a full grid scan because
                    // MatchDetector only re-scans those specific rows/columns.
                    MarkAllColumnsDirty();

                    yield return _gravitySystem.ApplyGravity();
                }

                // Small delay between cascade iterations for visual clarity
                yield return new WaitForSeconds(0.1f);
            }

            // Safety check: warn if we hit the max cascade limit
            if (cascadeCount >= maxLoops)
            {
                Debug.LogWarning($"[CascadeController] Reached max cascade limit ({MAX_CASCADE_LOOPS}). Stopping to prevent infinite loop.");
            }

            // Notify listeners that cascades are complete
            OnCascadeComplete?.Invoke(cascadeCount);
        }

        /// <summary>
        /// Marks all columns as dirty in the MatchDetector.
        /// Called after gravity since tiles can shift in any column.
        /// </summary>
        private void MarkAllColumnsDirty()
        {
            for (int c = 0; c < _gridData.Cols; c++)
            {
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    MatchDetector.MarkDirty(c, r);
                }
            }
        }

        /// <summary>
        /// Destroys all matched tiles with animation. Creates special tiles from
        /// Match4/Match5/MatchL patterns. Activates existing SpecialTiles caught
        /// in the destruction set (chain reactions).
        /// Fires OnTilesDestroyed event for scoring/collection.
        ///
        /// Uses pre-allocated scratch collections to avoid per-call GC allocations.
        /// Marks destroyed positions as dirty in MatchDetector for next scan.
        /// </summary>
        private IEnumerator DestroyMatches(List<Match> matches, int cascadeMultiplier)
        {
            // Clear all scratch collections from previous iteration
            _specialCreations.Clear();
            _specialPositions.Clear();
            _allTilesToDestroy.Clear();
            _destroyPositions.Clear();
            _specialsToActivate.Clear();
            _processedSpecials.Clear();
            _activationQueue.Clear();
            _viewsToRelease.Clear();

            // --- Phase 1: Identify which matches create special tiles ---
            for (int i = 0; i < matches.Count; i++)
            {
                var match = matches[i];
                if (SpecialTileFactory.MatchCreatesSpecial(match.Type))
                {
                    var special = SpecialTileFactory.CreateFromMatch(match);
                    // _specialPositions.Add returning false = another match
                    // already claims this cell this iteration. Creating both
                    // made the second SetTile/SetTileViewAt silently clobber
                    // the first — leaking its TileView out of the pool as a
                    // permanent ghost sprite.
                    if (special != null && _specialPositions.Add(match.SpecialTilePosition))
                    {
                        var creation = new SpecialTileCreation
                        {
                            Special = special,
                            Position = match.SpecialTilePosition
                        };
                        _specialCreations.Add(creation);
                    }
                }
            }

            // --- Phase 2: Collect all tiles to destroy, EXCLUDING special creation positions ---
            for (int i = 0; i < matches.Count; i++)
            {
                var match = matches[i];
                for (int j = 0; j < match.Tiles.Count; j++)
                {
                    var tile = match.Tiles[j];
                    if (tile == null) continue;

                    // Only include tiles that can match (normal tiles)
                    // OR tiles that are SpecialTiles (for chain activation)
                    if (!tile.CanMatch() && !(tile is SpecialTile)) continue;

                    // Skip the position where a new special tile will be placed
                    if (_specialPositions.Contains(tile.GridPosition)) continue;

                    _allTilesToDestroy.Add(tile);
                    _destroyPositions.Add(tile.GridPosition);
                }
            }

            // --- Phase 3: Activate any existing SpecialTiles caught in the destruction set ---
            foreach (var tile in _allTilesToDestroy)
            {
                if (tile is SpecialTile existingSpecial)
                {
                    _specialsToActivate.Add(existingSpecial);
                }
            }

            // Drain externally queued specials (e.g. swapped against a normal tile by player).
            // These need to be activated even though they were never part of a match.
            for (int i = 0; i < _externalActivations.Count; i++)
            {
                var ext = _externalActivations[i];
                if (ext == null) continue;
                _specialsToActivate.Add(ext);
                // Make sure the special tile itself is destroyed after activation,
                // since it's not part of any match.
                _allTilesToDestroy.Add(ext);
                _destroyPositions.Add(ext.GridPosition);
            }
            _externalActivations.Clear();

            // Handle combo activation (two SpecialTiles swapped together).
            if (_hasPendingCombo)
            {
                var comboAffected = SpecialTileActivator.GetComboAffectedPositions(
                    _gridData, _comboTypeA, _comboTypeB, _comboPosition);

                GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
                {
                    PowerUpType = $"Combo_{_comboTypeA}_{_comboTypeB}",
                    Position = _comboPosition,
                    AffectedPositions = comboAffected,
                    IsMegaCombo = true
                });

                for (int i = 0; i < comboAffected.Length; i++)
                {
                    var p = comboAffected[i];
                    if (!_gridData.IsValidPosition(p)) continue;
                    if (_specialPositions.Contains(p)) continue;
                    var t = _gridData.GetTile(p.x, p.y);
                    if (t == null) continue;
                    if (_allTilesToDestroy.Add(t))
                    {
                        _destroyPositions.Add(p);
                        if (t is SpecialTile chained && !_processedSpecials.Contains(p))
                            _activationQueue.Enqueue(chained);
                    }
                }

                _hasPendingCombo = false;
            }

            // Process chain activations — activated specials may hit other specials
            for (int i = 0; i < _specialsToActivate.Count; i++)
                _activationQueue.Enqueue(_specialsToActivate[i]);

            while (_activationQueue.Count > 0)
            {
                var special = _activationQueue.Dequeue();
                var pos = special.GridPosition;

                // Skip if already processed (prevents infinite loops)
                if (!_processedSpecials.Add(pos)) continue;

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
                for (int i = 0; i < affected.Length; i++)
                {
                    var affectedPos = affected[i];
                    // Don't destroy positions reserved for new special tile creation
                    if (_specialPositions.Contains(affectedPos)) continue;
                    if (!_gridData.IsValidPosition(affectedPos)) continue;

                    var affectedTile = _gridData.GetTile(affectedPos.x, affectedPos.y);
                    if (affectedTile == null) continue;

                    if (_allTilesToDestroy.Add(affectedTile))
                    {
                        _destroyPositions.Add(affectedPos);

                        // If the affected tile is itself a SpecialTile, queue it for chain activation
                        if (affectedTile is SpecialTile chainSpecial)
                        {
                            _activationQueue.Enqueue(chainSpecial);
                        }
                    }
                }
            }

            // --- Phase 4: Mark destroyed positions dirty and fire events ---
            foreach (var tile in _allTilesToDestroy)
            {
                tile.IsMatched = true;
                // Mark destroyed position dirty so MatchDetector re-scans affected rows/columns
                MatchDetector.MarkDirty(tile.GridPosition);
            }

            // Fire event for collection/scoring systems
            OnTilesDestroyed?.Invoke(matches, cascadeMultiplier);

            // --- Phase 5: JuiceBurst — single-phase Royal-Match-style destruction ---
            // Replaces the old highlight + destroy two-phase pipeline. Each tile flashes
            // chromatic white, squashes to 1.4×, spawns a shockwave ring + spark fan,
            // then shrinks/spins to zero. Total time: BURST_DURATION (~180ms).
            bool hasAnimations = false;

            foreach (var tile in _allTilesToDestroy)
            {
                var view = _gridView.GetTileViewAt(tile.GridPosition);
                if (view != null)
                {
                    view.AnimateMatchBurst(BURST_DURATION);
                    hasAnimations = true;

                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                    _gridView.RemoveTileViewAt(tile.GridPosition);

                    _viewsToRelease.Add(view);
                }
                else
                {
                    _gridData.ClearTile(tile.GridPosition.x, tile.GridPosition.y);
                }
            }

            // Also clear the grid data at special creation positions
            // (the old tile is being replaced, not kept)
            for (int i = 0; i < _specialCreations.Count; i++)
            {
                var creation = _specialCreations[i];
                var existingView = _gridView.GetTileViewAt(creation.Position);
                if (existingView != null)
                {
                    existingView.AnimateMatchBurst(BURST_DURATION);
                    hasAnimations = true;

                    _gridView.RemoveTileViewAt(creation.Position);
                    _viewsToRelease.Add(existingView);
                }
                _gridData.ClearTile(creation.Position.x, creation.Position.y);
                MatchDetector.MarkDirty(creation.Position);
            }

            // Publish screen shake for match-4+ — CameraShake consumes ScreenShakeEvent.
            // Keyed off the MATCH TYPE, not the cumulative tile count of the whole
            // step: two simultaneous match-3s (6 tiles) or an Élan row-clear used
            // to trigger the match-5 shake, which was never the intent.
            bool hasMatch4 = false;
            bool hasMatch5 = false;
            for (int i = 0; i < matches.Count; i++)
            {
                var type = matches[i].Type;
                if (type == MatchType.Match4) hasMatch4 = true;
                else if (type == MatchType.Match5 || type == MatchType.MatchL) hasMatch5 = true;
            }
            if (hasMatch4 || hasMatch5)
            {
                GameEvents.Publish(new GameEvents.ScreenShakeEvent
                {
                    Intensity = hasMatch5
                        ? GameConstants.SCREEN_SHAKE_MATCH5
                        : GameConstants.SCREEN_SHAKE_MATCH4,
                    Duration = GameConstants.SCREEN_SHAKE_MATCH_DURATION
                });
            }

            // Wait for the burst animation to complete before applying gravity.
            if (hasAnimations)
            {
                yield return new WaitForSeconds(BURST_DURATION);
            }

            // Return views to pool after animation completes
            for (int i = 0; i < _viewsToRelease.Count; i++)
            {
                _poolManager.ReleaseTile(_viewsToRelease[i]);
            }

            // --- Phase 6: Place new SpecialTiles on the grid and create their views ---
            for (int i = 0; i < _specialCreations.Count; i++)
            {
                var creation = _specialCreations[i];

                // Place the SpecialTile in grid data
                _gridData.SetTile(creation.Position.x, creation.Position.y, creation.Special);

                // Create a visual representation using a companion Tile with the special TileType
                CreateSpecialTileView(creation.Special, creation.Position);

                // Mark the new special tile position dirty
                MatchDetector.MarkDirty(creation.Position);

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
        /// Marks destroyed positions dirty for subsequent match detection.
        /// </summary>
        public IEnumerator DestroyTilesAt(List<Vector2Int> positions, bool protectIngredients = false)
        {
            var viewsToRelease = new List<TileView>();
            bool hasAnimations = false;

            for (int i = 0; i < positions.Count; i++)
            {
                var pos = positions[i];
                if (!_gridData.IsValidPosition(pos)) continue;

                var tile = _gridData.GetTile(pos.x, pos.y);
                if (tile == null) continue;

                // Kitchen invariant: specials/effects only destroy fillers —
                // ingredients are consumed exclusively by recipe matches.
                if (protectIngredients && tile is Tile t && TileTypeHelper.IsIngredient(t.Type))
                    continue;

                // Mark dirty for next match detection pass
                MatchDetector.MarkDirty(pos);

                var view = _gridView.GetTileViewAt(pos);
                if (view != null)
                {
                    view.AnimateMatchBurst(BURST_DURATION);
                    hasAnimations = true;

                    _gridData.ClearTile(pos.x, pos.y);
                    _gridView.RemoveTileViewAt(pos);
                    viewsToRelease.Add(view);
                }
            }

            if (hasAnimations)
            {
                yield return new WaitForSeconds(BURST_DURATION);
            }

            for (int i = 0; i < viewsToRelease.Count; i++)
            {
                _poolManager.ReleaseTile(viewsToRelease[i]);
            }

            // Apply gravity after destruction
            if (_gravitySystem.HasEmptyCells())
            {
                MarkAllColumnsDirty();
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
