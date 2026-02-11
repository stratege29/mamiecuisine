using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Type-safe Event Bus for inter-system communication.
    /// All game events are published and consumed through this static class.
    /// Uses struct-based events for zero-allocation publishing.
    ///
    /// Usage:
    ///   GameEvents.Subscribe&lt;ScoreChangedEvent&gt;(OnScoreChanged);
    ///   GameEvents.Publish(new ScoreChangedEvent { NewScore = 500 });
    ///   GameEvents.Unsubscribe&lt;ScoreChangedEvent&gt;(OnScoreChanged);
    /// </summary>
    public static class GameEvents
    {
        #region Event Bus Core

        /// <summary>
        /// Internal storage for all event subscriptions, keyed by event type.
        /// </summary>
        private static readonly Dictionary<Type, Delegate> _eventTable = new Dictionary<Type, Delegate>();

        /// <summary>
        /// Subscribe a handler to an event type. The handler will be called each time
        /// the event is published. Always unsubscribe in OnDisable/OnDestroy to prevent leaks.
        /// </summary>
        /// <typeparam name="T">The event struct type to listen for.</typeparam>
        /// <param name="handler">The callback to invoke when the event fires.</param>
        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            var eventType = typeof(T);
            if (_eventTable.TryGetValue(eventType, out var existing))
            {
                _eventTable[eventType] = Delegate.Combine(existing, handler);
            }
            else
            {
                _eventTable[eventType] = handler;
            }
        }

        /// <summary>
        /// Unsubscribe a handler from an event type. Must match the exact handler reference
        /// that was used in Subscribe. Failing to unsubscribe causes memory leaks.
        /// </summary>
        /// <typeparam name="T">The event struct type to stop listening to.</typeparam>
        /// <param name="handler">The callback to remove.</param>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var eventType = typeof(T);
            if (_eventTable.TryGetValue(eventType, out var existing))
            {
                var remaining = Delegate.Remove(existing, handler);
                if (remaining == null)
                {
                    _eventTable.Remove(eventType);
                }
                else
                {
                    _eventTable[eventType] = remaining;
                }
            }
        }

        /// <summary>
        /// Publish an event to all subscribers. Handlers are invoked synchronously
        /// in the order they were subscribed. Exceptions in individual handlers are caught
        /// and logged, allowing remaining handlers to execute.
        /// </summary>
        /// <typeparam name="T">The event struct type to publish.</typeparam>
        /// <param name="eventData">The event data to pass to all handlers.</param>
        public static void Publish<T>(T eventData) where T : struct
        {
            var eventType = typeof(T);
            if (_eventTable.TryGetValue(eventType, out var existing))
            {
                var action = existing as Action<T>;
                if (action != null)
                {
                    // Iterate through individual handlers to ensure exceptions
                    // in one handler don't prevent others from executing
                    foreach (var handler in action.GetInvocationList())
                    {
                        try
                        {
                            (handler as Action<T>)?.Invoke(eventData);
                        }
                        catch (Exception e)
                        {
                            Debug.LogError(
                                $"[GameEvents] Exception while publishing {typeof(T).Name}: {e.Message}\n{e.StackTrace}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Removes all subscriptions. Call this during scene cleanup or application quit
        /// to ensure a clean slate. Use with caution -- all handlers are lost.
        /// </summary>
        public static void ClearAll()
        {
            _eventTable.Clear();
        }

        /// <summary>
        /// Returns the number of subscribers for a given event type.
        /// Useful for debugging and diagnostics.
        /// </summary>
        public static int GetSubscriberCount<T>() where T : struct
        {
            var eventType = typeof(T);
            if (_eventTable.TryGetValue(eventType, out var existing))
            {
                return existing.GetInvocationList().Length;
            }
            return 0;
        }

        #endregion

        #region Game State Events

        /// <summary>
        /// Fired when the game transitions between states (e.g., MainMenu -> Loading -> Market).
        /// Published by: GameManager.ChangeState()
        /// Consumed by: UIManager, AudioManager, SceneLoader, all managers that react to state changes.
        /// </summary>
        public struct GameStateChangedEvent
        {
            /// <summary>The state we are leaving.</summary>
            public GameState PreviousState;
            /// <summary>The state we are entering.</summary>
            public GameState NewState;
        }

        /// <summary>
        /// Fired when a scene finishes loading (including additive loads).
        /// Published by: SceneLoader
        /// Consumed by: GameManager, UIManager, any system that needs post-load initialization.
        /// </summary>
        public struct SceneLoadedEvent
        {
            /// <summary>Name of the scene that was loaded.</summary>
            public string SceneName;
            /// <summary>Whether the scene was loaded additively.</summary>
            public bool IsAdditive;
        }

        #endregion

        #region Level Flow Events

        /// <summary>
        /// Fired when a new level begins (before the market stage starts).
        /// Published by: LevelManager
        /// Consumed by: UIManager (show level intro), AudioManager (set zone music), GridEngine.
        /// </summary>
        public struct LevelStartedEvent
        {
            /// <summary>The level number (1-based).</summary>
            public int LevelNumber;
            /// <summary>Name of the dish for this level (e.g., "Garba").</summary>
            public string DishName;
            /// <summary>Name of the city/location (e.g., "Adjame").</summary>
            public string CityName;
        }

        /// <summary>
        /// Fired when a level is completed successfully (all 3 stages passed).
        /// Published by: LevelManager
        /// Consumed by: UIManager (results screen), SaveManager, AnalyticsManager, ProgressionManager.
        /// </summary>
        public struct LevelCompletedEvent
        {
            /// <summary>The level number completed.</summary>
            public int LevelNumber;
            /// <summary>Total score across all stages.</summary>
            public int TotalScore;
            /// <summary>Stars earned (1-3, minimum across stages).</summary>
            public int StarsEarned;
            /// <summary>Cauris rewarded for completing the level.</summary>
            public int CaurisRewarded;
        }

        /// <summary>
        /// Fired when a stage is failed (fire extinguished, no moves, or time out).
        /// Published by: GameplayManager
        /// Consumed by: UIManager (failure popup), AnalyticsManager, LivesManager.
        /// </summary>
        public struct LevelFailedEvent
        {
            /// <summary>The level number where failure occurred.</summary>
            public int LevelNumber;
            /// <summary>Which stage failed: "Market", "Kitchen", or "MamieChallenge".</summary>
            public string StageName;
            /// <summary>Reason for failure (e.g., "FireExtinguished", "NoMoves", "BudgetDepleted").</summary>
            public string FailReason;
        }

        #endregion

        #region Score and Economy Events

        /// <summary>
        /// Fired when the player's score changes during a stage.
        /// Published by: ScoreManager
        /// Consumed by: UIManager (score display), StarCalculator.
        /// </summary>
        public struct ScoreChangedEvent
        {
            /// <summary>Previous score value.</summary>
            public int PreviousScore;
            /// <summary>New score value after the change.</summary>
            public int NewScore;
            /// <summary>The delta (positive for gain, negative for penalty).</summary>
            public int Delta;
        }

        /// <summary>
        /// Fired when the player's cauris balance changes (earned, spent, or gifted).
        /// Published by: EconomyManager
        /// Consumed by: UIManager (wallet display), MarketManager (budget tracking), SaveManager.
        /// </summary>
        public struct CaurisChangedEvent
        {
            /// <summary>Previous cauris balance.</summary>
            public int PreviousBalance;
            /// <summary>New cauris balance.</summary>
            public int NewBalance;
            /// <summary>The delta amount (positive = earned, negative = spent).</summary>
            public int Delta;
            /// <summary>Source of the change (e.g., "MarketBudget", "LevelReward", "DailyLogin", "IAP").</summary>
            public string Source;
        }

        #endregion

        #region Fire Gauge Events

        /// <summary>
        /// Fired when the fire gauge value changes during kitchen/mamie stages.
        /// Published by: FireGaugeManager
        /// Consumed by: UIManager (gauge visual), AudioManager (adaptive music intensity), ScoreMultiplier.
        /// </summary>
        public struct FireGaugeChangedEvent
        {
            /// <summary>Current fire gauge value (0 to FIRE_MAX).</summary>
            public float CurrentValue;
            /// <summary>Maximum fire gauge value (typically 100).</summary>
            public float MaxValue;
            /// <summary>Normalized value (0.0 to 1.0).</summary>
            public float NormalizedValue;
            /// <summary>Current fire zone ("Cold", "Tepid", "Ok", "Good", "Hot").</summary>
            public string FireZone;
            /// <summary>Score multiplier for the current zone (0.5x to 3x).</summary>
            public float ScoreMultiplier;
        }

        #endregion

        #region Match and Gameplay Events

        /// <summary>
        /// Fired when a valid match is detected on the grid (3+, L-shape, etc.).
        /// Published by: GridEngine (match detection system)
        /// Consumed by: ScoreManager, AnimationController, VFXManager, AudioManager, BasketManager (market).
        /// </summary>
        public struct MatchDetectedEvent
        {
            /// <summary>Type of match: "Match3", "Match4", "Match5", "MatchL".</summary>
            public string MatchType;
            /// <summary>Number of tiles involved in the match.</summary>
            public int TileCount;
            /// <summary>Grid positions of all matched tiles (row, col pairs).</summary>
            public Vector2Int[] MatchedPositions;
            /// <summary>Whether this match is a recipe match (kitchen) or classic match (market/filler).</summary>
            public bool IsRecipeMatch;
            /// <summary>Whether this match was caused by a cascade (automatic) or player input.</summary>
            public bool IsCascade;
            /// <summary>Cascade depth (0 = player-initiated, 1+ = cascade chain step).</summary>
            public int CascadeDepth;
        }

        /// <summary>
        /// Fired when a dish is successfully produced in the kitchen (3 different recipe ingredients matched).
        /// Published by: GridEngine (recipe match system)
        /// Consumed by: UIManager (dish counter), ScoreManager, FireGaugeManager, AudioManager, VFXManager.
        /// </summary>
        public struct DishProducedEvent
        {
            /// <summary>Name of the dish produced (e.g., "Garba").</summary>
            public string DishName;
            /// <summary>Total dishes produced so far in this stage.</summary>
            public int TotalProduced;
            /// <summary>Target number of dishes to complete the stage.</summary>
            public int TargetCount;
            /// <summary>Whether this dish was produced by a cascade (automatic bonus).</summary>
            public bool FromCascade;
        }

        /// <summary>
        /// Fired when a combo occurs (cascade chain of multiple matches).
        /// Published by: GridEngine (cascade system)
        /// Consumed by: UIManager (combo text/animation), ScoreManager (combo bonus), AudioManager, HapticManager.
        /// </summary>
        public struct ComboEvent
        {
            /// <summary>Number of consecutive matches in the cascade chain.</summary>
            public int ComboCount;
            /// <summary>Total bonus points awarded for this combo.</summary>
            public int BonusPoints;
            /// <summary>Whether this triggers the special "DJAKOUADJO!" celebration (5+ cascade).</summary>
            public bool IsMegaCombo;
        }

        #endregion

        #region Power-Up Events

        /// <summary>
        /// Fired when a power-up or special tile is activated.
        /// Published by: PowerUpManager / GridEngine
        /// Consumed by: AnimationController, VFXManager, AudioManager, HapticManager, GridEngine (apply effect).
        /// </summary>
        public struct PowerUpActivatedEvent
        {
            /// <summary>Type of power-up: "Elan", "Tornade", "Explosion", "PoussePousse", "AllumeFeu", "Melangeur", "OeilDeMamie", "PanierDAvance".</summary>
            public string PowerUpType;
            /// <summary>Grid position where the power-up was activated (if applicable).</summary>
            public Vector2Int Position;
            /// <summary>Grid positions affected by the power-up activation.</summary>
            public Vector2Int[] AffectedPositions;
            /// <summary>Whether this is a mega-combo (two special tiles combined).</summary>
            public bool IsMegaCombo;
        }

        #endregion

        #region Market Events

        /// <summary>
        /// Fired when an ingredient is collected into the basket during the market stage.
        /// Published by: BasketManager
        /// Consumed by: UIManager (basket display), AnalyticsManager.
        /// </summary>
        public struct IngredientCollectedEvent
        {
            /// <summary>Name/type of the ingredient collected.</summary>
            public string IngredientName;
            /// <summary>Current count of this ingredient in the basket.</summary>
            public int CurrentCount;
            /// <summary>Maximum count for this ingredient (cap = 8).</summary>
            public int MaxCount;
            /// <summary>Total ingredients collected across all types.</summary>
            public int TotalCollected;
            /// <summary>Whether this ingredient has reached its cap (8/8).</summary>
            public bool IsMaxed;
        }

        /// <summary>
        /// Fired when the market budget changes (decreases over time).
        /// Published by: MarketManager
        /// Consumed by: UIManager (budget display), AudioManager (coin sounds).
        /// </summary>
        public struct MarketBudgetChangedEvent
        {
            /// <summary>Remaining budget in cauris.</summary>
            public int RemainingBudget;
            /// <summary>Starting budget for this market stage.</summary>
            public int StartingBudget;
            /// <summary>Normalized remaining (0.0 to 1.0).</summary>
            public float NormalizedRemaining;
        }

        #endregion

        #region Stage Transition Events

        /// <summary>
        /// Fired when a stage begins (market, kitchen, or mamie challenge).
        /// Published by: StageManager
        /// Consumed by: UIManager, GridEngine, AudioManager, all stage-specific systems.
        /// </summary>
        public struct StageStartedEvent
        {
            /// <summary>Stage type: "Market", "Kitchen", or "MamieChallenge".</summary>
            public string StageType;
            /// <summary>The level number this stage belongs to.</summary>
            public int LevelNumber;
        }

        /// <summary>
        /// Fired when a stage ends (success or failure).
        /// Published by: StageManager
        /// Consumed by: UIManager (transition screen), LevelManager, AnalyticsManager.
        /// </summary>
        public struct StageEndedEvent
        {
            /// <summary>Stage type: "Market", "Kitchen", or "MamieChallenge".</summary>
            public string StageType;
            /// <summary>Whether the stage was completed successfully.</summary>
            public bool IsSuccess;
            /// <summary>Stars earned for this stage (0 if failed).</summary>
            public int StarsEarned;
            /// <summary>Score earned in this stage.</summary>
            public int Score;
        }

        #endregion

        #region UI Events

        /// <summary>
        /// Fired when the pause state changes.
        /// Published by: UIManager / InputManager
        /// Consumed by: GameManager, AudioManager, all gameplay systems (freeze/resume).
        /// </summary>
        public struct PauseStateChangedEvent
        {
            /// <summary>True if the game is now paused, false if resumed.</summary>
            public bool IsPaused;
        }

        #endregion

        #region Editor Support

#if UNITY_EDITOR
        /// <summary>
        /// Clears all subscriptions when entering play mode to prevent stale references.
        /// </summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _eventTable.Clear();
        }
#endif

        #endregion
    }
}
