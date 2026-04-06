using UnityEngine;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Core interfaces that define the contracts between game systems.
    /// These interfaces decouple the Core architecture from gameplay implementations.
    ///
    /// Implementing classes live in the Gameplay namespace; the Core only depends
    /// on these interfaces, never on concrete gameplay types.
    /// </summary>

    #region Tile Interfaces

    /// <summary>
    /// Represents a tile that can participate in match detection.
    /// Implemented by ingredient tiles (market and kitchen) and filler tiles (kitchen).
    /// </summary>
    public interface IMatchable
    {
        /// <summary>
        /// The type identifier for this tile (e.g., "Tomate", "Charbon", "Elan").
        /// Used by the match detection system to determine if tiles can form a match.
        /// </summary>
        string TileType { get; }

        /// <summary>
        /// The tile's current position on the grid (col, row).
        /// Updated whenever the tile moves (swap, gravity fall).
        /// </summary>
        Vector2Int GridPosition { get; set; }

        /// <summary>
        /// True if this tile has been flagged as part of a match and is pending removal.
        /// Set by the match detection system, cleared after the tile is processed.
        /// </summary>
        bool IsMatched { get; set; }

        /// <summary>
        /// Returns true if this tile is currently eligible for matching.
        /// Returns false if the tile is animating, locked, or has reached
        /// its collection cap (e.g., ingredient at 8/8 in market).
        /// </summary>
        bool CanMatch();
    }

    /// <summary>
    /// Represents a single cell in the grid.
    /// The grid is a 2D array of IGridCell instances.
    /// Each cell may hold one tile or be empty.
    /// </summary>
    public interface IGridCell
    {
        /// <summary>
        /// Row index (0 = bottom row, increasing upward).
        /// </summary>
        int Row { get; }

        /// <summary>
        /// Column index (0 = leftmost column, increasing rightward).
        /// </summary>
        int Col { get; }

        /// <summary>
        /// True if no tile occupies this cell.
        /// </summary>
        bool IsEmpty { get; }

        /// <summary>
        /// The tile currently occupying this cell, or null if empty.
        /// </summary>
        IMatchable CurrentTile { get; }

        /// <summary>
        /// Places a tile in this cell. Removes the previous tile if any.
        /// Updates the tile's GridPosition to match this cell.
        /// </summary>
        /// <param name="tile">The tile to place in this cell.</param>
        void SetTile(IMatchable tile);

        /// <summary>
        /// Removes the current tile from this cell, leaving it empty.
        /// Does not destroy the tile object.
        /// </summary>
        void ClearTile();
    }

    #endregion

    #region Power-Up Interface

    /// <summary>
    /// Represents a special tile or purchasable power-up that can be activated
    /// to produce an area effect on the grid.
    ///
    /// Special tiles (Elan, Tornade, Explosion) implement this interface.
    /// Purchasable power-ups (Melangeur, Oeil de Mamie) also implement it.
    /// </summary>
    public interface IPowerUp
    {
        /// <summary>
        /// The type of power-up (e.g., "Elan", "Tornade", "Explosion", "Melangeur").
        /// </summary>
        string PowerUpType { get; }

        /// <summary>
        /// Activates the power-up effect on the grid.
        /// The grid parameter provides access to all cells for applying the effect.
        ///
        /// In the kitchen, special tile effects only destroy fillers (ingredients are protected).
        /// In the market, special tile effects destroy and collect all tiles.
        /// </summary>
        /// <param name="grid">The grid to apply the effect to.</param>
        /// <param name="activationPosition">The position where the power-up was activated.</param>
        void Activate(IGridCell[,] grid, Vector2Int activationPosition);

        /// <summary>
        /// Returns the grid positions that will be affected by this power-up
        /// if activated at the given position. Used for preview highlights.
        /// </summary>
        /// <param name="grid">The grid to calculate affected positions on.</param>
        /// <param name="activationPosition">The hypothetical activation position.</param>
        /// <returns>Array of grid positions that would be affected.</returns>
        Vector2Int[] GetAffectedPositions(IGridCell[,] grid, Vector2Int activationPosition);
    }

    #endregion

    #region Filler Interface

    /// <summary>
    /// Represents a filler tile in the kitchen grid.
    /// Fillers are non-recipe tiles that fill empty spaces and provide bonus effects when matched.
    ///
    /// Types: Charbon (fire boost), Maggi (score x2), Piment (timed multiplier),
    ///        Eau (area clear fillers), Ustensile (horizontal compaction).
    /// </summary>
    public interface IFiller : IMatchable
    {
        /// <summary>
        /// The specific filler type (e.g., "Charbon", "Maggi", "Piment", "Eau", "Ustensile").
        /// </summary>
        string FillerType { get; }

        /// <summary>
        /// Returns true if this filler can be destroyed by special tile effects.
        /// In the kitchen, fillers are always destroyable by specials while ingredients are not.
        /// In some Mamie challenges, specific fillers may become indestructible obstacles.
        /// </summary>
        bool CanBeDestroyed();
    }

    #endregion

    #region Recipe Interface

    /// <summary>
    /// Represents a dish/recipe that can be produced in the kitchen stage.
    /// A dish is produced by aligning 3 (or 4 in VIP challenge) different
    /// recipe ingredients in a row on the kitchen grid.
    /// </summary>
    public interface IProducible
    {
        /// <summary>
        /// Name of the dish (e.g., "Garba", "Alloco", "Kedjenou").
        /// </summary>
        string DishName { get; }

        /// <summary>
        /// The ingredient types required to produce this dish.
        /// Typically 3 types; 4 for the "Plat VIP" Mamie challenge.
        /// All must be aligned adjacent to complete the recipe.
        /// </summary>
        string[] RequiredIngredients { get; }

        /// <summary>
        /// Returns true if the provided set of tile types satisfies the recipe.
        /// Order does not matter -- any permutation of the required ingredients is valid.
        /// </summary>
        /// <param name="tileTypes">The tile types to check against the recipe.</param>
        bool IsComplete(string[] tileTypes);
    }

    #endregion

    #region Ingredient Interface

    /// <summary>
    /// Represents an ingredient tile that can be collected (market) or used in recipes (kitchen).
    /// Extends IMatchable with ingredient-specific properties.
    /// </summary>
    public interface IIngredient : IMatchable
    {
        /// <summary>
        /// The ingredient type name (e.g., "Tomate", "Poisson", "Attieke").
        /// </summary>
        string IngredientName { get; }

        /// <summary>
        /// Whether this is the raw (market) or cooked (kitchen) visual variant.
        /// Affects the sprite/visual but not gameplay behavior.
        /// </summary>
        bool IsCooked { get; }

        /// <summary>
        /// True if this ingredient is a legendary type (Adjovan, Kankankan, Sel du Village).
        /// Legendary ingredients have special activation effects.
        /// </summary>
        bool IsLegendary { get; }
    }

    #endregion

    #region Game Pressure Interface

    /// <summary>
    /// Abstraction for the "tension mechanic" that varies per game stage:
    /// - Market: BudgetManager (moves that deplete)
    /// - Kitchen: FireGauge (fire that decays)
    ///
    /// Allows shared systems to query game pressure state without knowing
    /// the specific stage implementation.
    /// </summary>
    public interface IGamePressure
    {
        /// <summary>
        /// Current pressure level normalized to 0-1.
        /// 0 = no pressure (safe), 1 = maximum pressure (game over threshold).
        /// </summary>
        float NormalizedLevel { get; }

        /// <summary>
        /// True when the pressure has reached its failure condition.
        /// Market: moves exhausted. Kitchen: fire extinguished.
        /// </summary>
        bool IsGameOver { get; }

        /// <summary>
        /// Called when a match occurs, allowing the pressure system to react.
        /// Market: no-op (moves only consumed on swap). Kitchen: boost fire.
        /// </summary>
        void OnMatchOccurred(int matchCount, int cascadeDepth);

        /// <summary>
        /// Called each frame to update time-based pressure changes.
        /// Market: drain budget over time. Kitchen: decay fire.
        /// </summary>
        void Tick(float deltaTime);
    }

    #endregion

    #region Saveable Interface

    /// <summary>
    /// Implemented by any system that needs to persist data between sessions.
    /// The SaveManager calls SaveData/LoadData on all registered ISaveable instances.
    /// </summary>
    public interface ISaveable
    {
        /// <summary>
        /// Unique key used to identify this system's save data.
        /// Must be constant and unique across all ISaveable implementations.
        /// </summary>
        string SaveKey { get; }

        /// <summary>
        /// Returns a JSON-serializable string representing the current state.
        /// Called by SaveManager when persisting game data.
        /// </summary>
        string SaveData();

        /// <summary>
        /// Restores state from a previously saved JSON string.
        /// Called by SaveManager when loading game data.
        /// </summary>
        /// <param name="jsonData">The JSON string to deserialize.</param>
        void LoadData(string jsonData);
    }

    #endregion

    #region Hostess Interface

    /// <summary>
    /// Interface for the Mamie hostess screen, allowing Gameplay to call UI
    /// without a direct assembly reference to MamieCuisine.UI.
    /// </summary>
    public interface IMamieHostess
    {
        /// <summary>
        /// Sets the current dish so dish-specific dialogues take priority over
        /// generic Mamie lines. Pass null to clear and use only generic lines.
        /// </summary>
        void SetCurrentDish(Data.SO_DishData dish);

        void ShowPreMarket(Data.SO_MamieData mamie, string dishName, System.Action onComplete);
        void ShowPreKitchen(Data.SO_MamieData mamie, string basketQuality, System.Action onComplete);
        void ShowPostKitchen(Data.SO_MamieData mamie, int stars, System.Action onComplete);
        void ShowDefeat(Data.SO_MamieData mamie, System.Action onComplete);
        void Hide();
    }

    #endregion
}
