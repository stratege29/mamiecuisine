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
            /// <summary>Which stage failed: "Market" or "Kitchen".</summary>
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
            /// <summary>World-space center of the match (for VFX spawning).</summary>
            public Vector3 WorldCenter;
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
            /// <summary>
            /// World position of the dish slot that produced this dish.
            /// Leave at Vector3.zero to have the VFX fall back to its configured position.
            /// </summary>
            public Vector3 WorldPosition;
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

        /// <summary>
        /// Fired when Derniere Chance is used to rescue the player from failure.
        /// Published by: FailureRescueManager / LevelFlowManager
        /// Consumed by: UIManager (rescue animation), InventoryManager (decrement stock), AudioManager.
        /// </summary>
        public struct DerniereChanceUsedEvent
        {
            /// <summary>How many Derniere Chance items remain in inventory after this use.</summary>
            public int RemainingCount;
        }

        /// <summary>
        /// Fired when a power-up enters tile targeting mode (Pilon or MainDeMamie).
        /// Published by: PowerUpManager
        /// Consumed by: UIManager (highlight grid, show cancel button), InputManager (enable tile selection).
        /// </summary>
        public struct TargetingModeEnteredEvent
        {
            /// <summary>Which power-up is in targeting mode: "Pilon" or "MainDeMamie".</summary>
            public string PowerUpType;
            /// <summary>How many tiles the player must select (1 for Pilon, 2 for MainDeMamie).</summary>
            public int TargetCount;
        }

        /// <summary>
        /// Fired when targeting mode ends, either by completing selection or cancelling.
        /// Published by: PowerUpManager
        /// Consumed by: UIManager (clear grid highlights, hide cancel button), InputManager (restore normal input).
        /// </summary>
        public struct TargetingModeExitedEvent
        {
            /// <summary>True if the player cancelled targeting, false if targets were successfully selected.</summary>
            public bool WasCancelled;
        }

        /// <summary>
        /// Fired when a power-up activation fails (e.g., no valid move for OeilDeMamie).
        /// Published by: KitchenGameManager
        /// Consumed by: ToastNotificationUI (show failure message).
        /// </summary>
        public struct PowerUpActivationFailedEvent
        {
            public string PowerUpType;
            public string Reason;
        }

        /// <summary>
        /// Fired when a special tile (Elan, Tornade, Explosion) is created from a match pattern.
        /// Published by: CascadeController (after Match4/Match5/MatchL destruction)
        /// Consumed by: VFXManager (spawn creation VFX), AudioManager (play creation SFX), UIManager.
        /// </summary>
        public struct SpecialTileCreatedEvent
        {
            /// <summary>Type of special tile: "Elan", "Tornade", "Explosion".</summary>
            public string SpecialType;
            /// <summary>Grid position where the special tile was placed.</summary>
            public Vector2Int Position;
            /// <summary>For Elan: true = horizontal line clear, false = vertical column clear.</summary>
            public bool IsHorizontal;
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
        /// Fired when a stage begins (market or kitchen).
        /// Published by: StageManager
        /// Consumed by: UIManager, GridEngine, AudioManager, all stage-specific systems.
        /// </summary>
        public struct StageStartedEvent
        {
            /// <summary>Stage type: "Market" or "Kitchen".</summary>
            public string StageType;
            /// <summary>The level number this stage belongs to.</summary>
            public int LevelNumber;
        }

        /// <summary>
        /// Fired during the pre-kitchen countdown ("3", "2", "1", "PRÉPARE!").
        /// Lets UI overlays show the countdown text without polling.
        /// Published by: KitchenGameManager
        /// Consumed by: KitchenStartCountdownUI.
        /// </summary>
        public struct KitchenStartCountdownEvent
        {
            /// <summary>Text to display for this beat ("3", "2", "1", "PRÉPARE!").</summary>
            public string Step;
            /// <summary>True for the final "PRÉPARE!" beat (UI uses a different style).</summary>
            public bool IsFinal;
        }

        /// <summary>
        /// Fired when the last dish is produced, just before the kitchen ends.
        /// Triggers slow-motion and celebration VFX/UI.
        /// Published by: KitchenGameManager
        /// Consumed by: UIManager (celebration overlay), VFXManager, AudioManager.
        /// </summary>
        public struct DishTargetCelebrationEvent
        {
            /// <summary>Name of the completed dish.</summary>
            public string DishName;
            /// <summary>Final score at the moment of completion.</summary>
            public int FinalScore;
        }

        /// <summary>
        /// Fired when a stage ends (success or failure).
        /// Published by: StageManager
        /// Consumed by: UIManager (transition screen), LevelManager, AnalyticsManager.
        /// </summary>
        public struct StageEndedEvent
        {
            /// <summary>Stage type: "Market" or "Kitchen".</summary>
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

        /// <summary>
        /// Fired when the player requests to restart the current level (e.g. from pause menu).
        /// Published by: PauseMenuUI
        /// Consumed by: LevelFlowManager (calls RetryLevel).
        /// </summary>
        public struct LevelRetryRequestedEvent { }

        /// <summary>
        /// Fired when the player requests to quit the current level and return to the map (e.g. from pause menu).
        /// Published by: PauseMenuUI
        /// Consumed by: LevelFlowManager (cleans up subscriptions + sections, then returns to map).
        /// </summary>
        public struct LevelQuitRequestedEvent { }

        #endregion

        #region Lives Events

        /// <summary>
        /// Fired when the player's lives (cooking energy) change.
        /// Published by: LivesManager
        /// Consumed by: LivesDisplayUI, NoLivesPopupUI, LevelFlowManager.
        /// </summary>
        public struct LivesChangedEvent
        {
            /// <summary>Current number of lives remaining.</summary>
            public int CurrentLives;
            /// <summary>Maximum lives capacity.</summary>
            public int MaxLives;
            /// <summary>Seconds until next life regenerates. -1 if lives are full.</summary>
            public float SecondsUntilNextLife;
        }

        #endregion

        #region Mamie Challenge Events

        /// <summary>
        /// Fired when a Mamie challenge (Stage 3) starts.
        /// Published by: MamieChallengeManager
        /// Consumed by: UIManager (MamieBannerUI, MamieDialogueUI), AudioManager.
        /// </summary>
        public struct MamieChallengeStartedEvent
        {
            /// <summary>Name of the Mamie character.</summary>
            public string MamieName;
            /// <summary>Type of constraint applied.</summary>
            public string ConstraintType;
            /// <summary>Level number this challenge belongs to.</summary>
            public int LevelNumber;
        }

        /// <summary>
        /// Fired when a Mamie challenge ends (victory or defeat).
        /// Published by: MamieChallengeManager
        /// Consumed by: UIManager (results), MamieStarsManager, LevelFlowManager.
        /// </summary>
        public struct MamieChallengeEndedEvent
        {
            /// <summary>Name of the Mamie character.</summary>
            public string MamieName;
            /// <summary>Whether the player won the challenge.</summary>
            public bool IsVictory;
            /// <summary>Score earned during the challenge.</summary>
            public int Score;
            /// <summary>Stars earned (0-3).</summary>
            public int Stars;
            /// <summary>Cauris reward for winning.</summary>
            public int CaurisReward;
            /// <summary>Mamie Stars earned (0-1).</summary>
            public int MamieStarsEarned;
        }

        /// <summary>
        /// Fired when move count changes in "Commande Speciale" mode.
        /// Published by: MamieChallengeManager
        /// Consumed by: UI (move counter display).
        /// </summary>
        public struct MoveCountChangedEvent
        {
            /// <summary>Remaining moves.</summary>
            public int RemainingMoves;
            /// <summary>Total moves allowed.</summary>
            public int TotalMoves;
        }

        /// <summary>
        /// Fired when Mamie Stars inventory changes.
        /// Published by: MamieStarsManager
        /// Consumed by: UIManager (star counter), ShopSystem.
        /// </summary>
        public struct MamieStarsChangedEvent
        {
            /// <summary>Current total Mamie Stars.</summary>
            public int TotalStars;
            /// <summary>Delta change (+1 typically).</summary>
            public int Delta;
        }

        #endregion

        #region Tutorial Events

        /// <summary>
        /// Fired when a tutorial step changes (shown, advanced, or completed).
        /// Published by: TutorialManager
        /// Consumed by: TutorialOverlayUI, TutorialInputGate, SpotlightController.
        /// </summary>
        public struct TutorialStepChangedEvent
        {
            /// <summary>Index of the current tutorial step (0-based). -1 when tutorial ends.</summary>
            public int StepIndex;
            /// <summary>Message text to display for this step (Mamie dialogue).</summary>
            public string StepMessage;
            /// <summary>Whether this is the last step in the current sequence.</summary>
            public bool IsLastStep;
            /// <summary>ID of the RectTransform to spotlight. Empty = no specific target.</summary>
            public string TargetId;
            /// <summary>Show animated hand pointer on the target.</summary>
            public bool ShowPointer;
            /// <summary>Block input outside the spotlighted target.</summary>
            public bool BlockInputOutsideTarget;
            /// <summary>Where to position the tutorial text relative to the target.</summary>
            public int TextPosition; // 0=Auto, 1=Top, 2=Bottom, 3=Center
            /// <summary>Required action to advance: 0=None, 1=Tap, 2=Swipe, 3=WaitForMatch.</summary>
            public int RequiredAction;
        }

        /// <summary>
        /// Fired when the player requests to skip the tutorial (skip button).
        /// Published by: TutorialOverlayUI
        /// Consumed by: TutorialManager
        /// </summary>
        public struct TutorialSkipRequestedEvent { }

        /// <summary>
        /// Fired when the player taps the tutorial overlay to advance.
        /// Published by: TutorialOverlayUI
        /// Consumed by: TutorialManager
        /// </summary>
        public struct TutorialTapEvent { }

        /// <summary>
        /// Fired when the tutorial enters/leaves a state that should pause gameplay timers
        /// (e.g. fire gauge). Published by TutorialManager.
        /// Consumed by: FireGaugeManager (via KitchenGameManager).
        /// </summary>
        public struct TutorialPauseEvent
        {
            /// <summary>True = pause gameplay timers, False = resume.</summary>
            public bool IsPaused;
        }

        /// <summary>
        /// Fired by TutorialManager to request a full kitchen grid reset (re-apply tutorial layout).
        /// Used between filler tutorial steps so each lesson starts from a clean, hand-authored cluster
        /// regardless of cascades from the previous match.
        /// Consumed by: KitchenGameManager.
        /// </summary>
        public struct TutorialGridResetRequestedEvent
        {
        }

        #endregion

        #region Economy Events (Sprint 9)

        /// <summary>
        /// Fired when a power-up or legendary inventory count changes.
        /// Published by: InventoryManager
        /// Consumed by: UIManager (inventory display, power-up selection).
        /// </summary>
        public struct PowerUpInventoryChangedEvent
        {
            /// <summary>Type of power-up (as string for assembly decoupling).</summary>
            public string PowerUpType;
            /// <summary>New count after the change.</summary>
            public int NewCount;
            /// <summary>"Purchased", "Consumed", or "Granted".</summary>
            public string Action;
        }

        /// <summary>
        /// Fired when a player swap completes. Used by turn-counter power-ups (OeilDeMamie).
        /// </summary>
        public struct SwapCompletedEvent { }

        /// <summary>
        /// Fired when a timed power-up's timer updates. Consumed by UI for timer display.
        /// </summary>
        public struct PowerUpTimerUpdateEvent
        {
            public string PowerUpType;
            public float RemainingTime;
            public float TotalDuration;
        }

        /// <summary>
        /// Fired when a timed/counter power-up deactivates. Consumed by UI for cleanup.
        /// </summary>
        public struct PowerUpDeactivatedEvent
        {
            public string PowerUpType;
        }

        /// <summary>
        /// Fired when a power-up is unlocked via milestone progression.
        /// Published by: PowerUpRewardManager
        /// Consumed by: PowerUpUnlockPopupUI (tutorial popup).
        /// </summary>
        public struct PowerUpUnlockedEvent
        {
            /// <summary>Power-up type name (as string for assembly decoupling).</summary>
            public string PowerUpType;
            /// <summary>Level number that triggered the unlock.</summary>
            public int LevelNumber;
            /// <summary>Popup title (FR).</summary>
            public string TitleFR;
            /// <summary>Popup description (FR).</summary>
            public string DescriptionFR;
        }

        /// <summary>
        /// Fired when the free chest is ready to be opened.
        /// Published by: FreeChestManager
        /// Consumed by: MainMenuUI (chest button glow).
        /// </summary>
        public struct FreeChestReadyEvent { }

        /// <summary>
        /// Fired when the daily reward is claimed.
        /// Published by: DailyRewardManager
        /// Consumed by: UIManager (daily reward popup).
        /// </summary>
        public struct DailyRewardClaimedEvent
        {
            /// <summary>Day index (0-6).</summary>
            public int DayIndex;
            /// <summary>Cauris amount awarded.</summary>
            public int CaurisAmount;
            /// <summary>Bonus item name ("", "OeilDeMamie", "Melangeur", "RandomLegendary").</summary>
            public string BonusItem;
        }

        /// <summary>
        /// Fired when Credit Mamie safety net is claimed.
        /// Published by: CreditMamieManager
        /// Consumed by: UIManager (Credit Mamie popup confirmation).
        /// </summary>
        public struct CreditMamieClaimedEvent
        {
            /// <summary>Amount of cauris given (always 200).</summary>
            public int AmountGiven;
            /// <summary>New balance after credit.</summary>
            public int NewBalance;
        }

        #endregion

        #region Sprint 10 - Score Feedback Events

        /// <summary>
        /// Fired when a floating score popup should be shown.
        /// Published by: ScoringManager
        /// Consumed by: ScorePopupUI.
        /// </summary>
        public struct ScorePopupEvent
        {
            /// <summary>Points to display (e.g. "+100").</summary>
            public int Points;
            /// <summary>Active multiplier text (e.g. "x2!" or ""). Empty if no multiplier.</summary>
            public string MultiplierText;
            /// <summary>World position to spawn the popup near.</summary>
            public Vector3 WorldPosition;
            /// <summary>Whether this is from a recipe match (vs filler).</summary>
            public bool IsRecipeMatch;
        }

        /// <summary>
        /// Fired when a cascade combo event occurs (cascade depth 3+ or 5+).
        /// Published by: KitchenGameManager
        /// Consumed by: ComboDisplayUI, AudioManager, HapticManager.
        /// </summary>
        public struct CascadeComboEvent
        {
            /// <summary>Current cascade depth.</summary>
            public int CascadeDepth;
            /// <summary>Bonus points awarded for this combo.</summary>
            public int BonusPoints;
            /// <summary>True if this is a DJAKOUADJO! mega combo (5+).</summary>
            public bool IsMegaCombo;
        }

        /// <summary>
        /// Fired when a fire zone label should be displayed (on zone transition).
        /// Published by: FireGaugeManager
        /// Consumed by: FireGaugeUI.
        /// </summary>
        public struct FireZoneLabelEvent
        {
            /// <summary>Zone name ("Cold", "Tepid", "Ok", "Good", "Hot").</summary>
            public string ZoneName;
            /// <summary>Display label ("CHAUD!", "TIEDE...", "DANGER!", "OK", "BON!").</summary>
            public string DisplayLabel;
            /// <summary>True if this is the danger zone.</summary>
            public bool IsDanger;
        }

        /// <summary>
        /// Fired when the fire gauge approaches or enters the danger zone.
        /// Level 1: Tepid warning (fire &lt; 25, approaching cold).
        /// Level 2: Cold zone countdown (5 seconds to game over).
        /// Published by: FireGaugeManager
        /// Consumed by: FireGaugeUI (visual pulse/shake), AudioManager (warning SFX).
        /// </summary>
        public struct FireWarningEvent
        {
            /// <summary>1 = tepid warning (approaching danger), 2 = cold zone (5s countdown).</summary>
            public int WarningLevel;
            /// <summary>Current fire value at warning time.</summary>
            public float CurrentValue;
            /// <summary>Estimated seconds until cold zone (level 1) or until extinguished (level 2).</summary>
            public float SecondsUntilDanger;
        }

        /// <summary>
        /// Fired when a deadlock is detected and shuffle occurs.
        /// Published by: DeadlockResolver
        /// Consumed by: UI (shuffle animation), AudioManager.
        /// </summary>
        public struct DeadlockShuffleEvent
        {
            /// <summary>Number of shuffles performed so far (1-based, excludes the free shuffle).</summary>
            public int ShuffleCount;
            /// <summary>Maximum shuffles before failure.</summary>
            public int MaxShuffles;
            /// <summary>True if this shuffle is the free "Coup de Main de Mamie" shuffle.</summary>
            public bool IsFreeShuffle;
            /// <summary>True if this is the last paid shuffle before game over.</summary>
            public bool IsLastChance;
        }

        /// <summary>
        /// Fired when stage stars are calculated at end of a stage.
        /// Published by: StageStarTracker
        /// Consumed by: VictoryScreenUI, LevelFlowManager.
        /// </summary>
        public struct StageStarsCalculatedEvent
        {
            /// <summary>Stage type ("Market", "Kitchen").</summary>
            public string StageType;
            /// <summary>Stars earned (0-3).</summary>
            public int Stars;
            /// <summary>Total score for this stage.</summary>
            public int Score;
            /// <summary>Average fire zone value during the stage.</summary>
            public float AverageFireValue;
            /// <summary>Number of cascade x3+ chains.</summary>
            public int CascadeX3Count;
        }

        #endregion

        #region Sprint 11 - UI Events

        /// <summary>
        /// Fired when a transition should play between game screens.
        /// Published by: LevelFlowManager, GameManager
        /// Consumed by: TransitionManagerUI
        /// </summary>
        public struct TransitionRequestedEvent
        {
            /// <summary>"Loading", "MapToLevel", "MarketToKitchen", "KitchenToResult".</summary>
            public string TransitionType;
            /// <summary>Optional context (e.g., city name for MapToLevel).</summary>
            public string Context;
        }

        /// <summary>
        /// Fired when a level is unlocked for the first time.
        /// Published by: LevelManager
        /// Consumed by: LevelUnlockedPopupUI
        /// </summary>
        public struct LevelUnlockedEvent
        {
            public int LevelNumber;
            public string DishName;
            public string CityName;
        }

        /// <summary>
        /// Fired when the player achieves a new high score on a level.
        /// Published by: LevelFlowManager
        /// Consumed by: NewRecordPopupUI
        /// </summary>
        public struct NewRecordEvent
        {
            public int LevelNumber;
            public int OldScore;
            public int NewScore;
        }

        #endregion

        #region Sprint 12 - Mamie 5 Couches Events

        /// <summary>
        /// Fired when a Mamie voice comment should play during gameplay.
        /// Published by: VoiceManager
        /// Consumed by: SubtitleUI, AudioManager (play clip).
        /// </summary>
        public struct VoiceCommentEvent
        {
            /// <summary>Trigger type: "BonCoup", "Combo", "FeuBaisse", "PlatProduit", "Echec", "Inactivite".</summary>
            public string TriggerType;
            /// <summary>The selected phrase text (for subtitles).</summary>
            public string PhraseText;
            /// <summary>Audio clip key (for AudioManager lookup). Empty if placeholder.</summary>
            public string AudioClipKey;
            /// <summary>Mamie name who is speaking.</summary>
            public string MamieName;
        }

        /// <summary>
        /// Fired when a Mamie hostess screen should be displayed between stages.
        /// Published by: LevelFlowManager
        /// Consumed by: MamieHostessUI.
        /// </summary>
        public struct MamieHostessEvent
        {
            /// <summary>"PreMarket", "PreKitchen", "PostKitchen1Star", "PostKitchen2Stars", "PostKitchen3Stars", "Defeat".</summary>
            public string ScreenType;
            /// <summary>Mamie data for portrait and dialogue.</summary>
            public string MamieName;
            /// <summary>Dialogue text to display.</summary>
            public string DialogueText;
            /// <summary>Contextual info (e.g., dish name, basket quality rating).</summary>
            public string ContextInfo;
        }

        /// <summary>
        /// Fired when a subtitle should be shown/hidden.
        /// Published by: VoiceManager, MamieHostessUI
        /// Consumed by: SubtitleUI.
        /// </summary>
        public struct SubtitleEvent
        {
            /// <summary>True to show subtitle, false to hide.</summary>
            public bool Show;
            /// <summary>Text to display as subtitle.</summary>
            public string Text;
            /// <summary>Duration to display (seconds). 0 = until next event.</summary>
            public float Duration;
        }

        /// <summary>
        /// Fired when a Mamie is unlocked for the first time (beaten in boss fight).
        /// Published by: MamieStarsManager
        /// Consumed by: MamieGalleryUI.
        /// </summary>
        public struct MamieUnlockedEvent
        {
            /// <summary>Name of the Mamie unlocked.</summary>
            public string MamieName;
            /// <summary>City of the Mamie.</summary>
            public string CityName;
        }

        #endregion

        #region Sprint 13 - Map & Progression Events

        /// <summary>
        /// Fired when the player selects a level on the map.
        /// Published by: CoteIvoireMapUI
        /// Consumed by: LevelFlowManager, TransitionManagerUI.
        /// </summary>
        public struct MapLevelSelectedEvent
        {
            /// <summary>The level number selected on the map.</summary>
            public int LevelNumber;
            /// <summary>Dish name for display in popup.</summary>
            public string DishName;
            /// <summary>City/location name.</summary>
            public string CityName;
            /// <summary>Player's best stars on this level (0 if never played).</summary>
            public int BestStars;
            /// <summary>Player's best score on this level (0 if never played).</summary>
            public int BestScore;
        }

        /// <summary>
        /// Fired when a recipe is unlocked (first completion of a level).
        /// Published by: LevelFlowManager
        /// Consumed by: CahierRecettesUI.
        /// </summary>
        public struct RecipeUnlockedEvent
        {
            /// <summary>Name of the dish unlocked.</summary>
            public string DishName;
            /// <summary>City of origin.</summary>
            public string CityName;
            /// <summary>Level number that unlocked this recipe.</summary>
            public int LevelNumber;
        }

        /// <summary>
        /// Fired when the map should navigate to a specific zone.
        /// Published by: MapZoneButtonUI
        /// Consumed by: CoteIvoireMapUI.
        /// </summary>
        public struct MapZoneNavigateEvent
        {
            /// <summary>Zone index (1-based).</summary>
            public int ZoneIndex;
        }

        #endregion

        #region Sprint 14 - Audio & Feedback Events

        /// <summary>
        /// Published when audio volume settings change.
        /// Published by: SettingsScreenUI
        /// Consumed by: AudioManager.
        /// </summary>
        public struct AudioVolumeChangedEvent
        {
            /// <summary>"Music", "SFX", or "Voice".</summary>
            public string Category;
            /// <summary>New volume (0.0 to 1.0).</summary>
            public float Volume;
        }

        /// <summary>
        /// Published when screen shake feedback should occur.
        /// Published by: FeedbackOrchestrator
        /// Consumed by: GridView.
        /// </summary>
        public struct ScreenShakeEvent
        {
            /// <summary>Shake intensity (world units offset).</summary>
            public float Intensity;
            /// <summary>Shake duration in seconds.</summary>
            public float Duration;
        }

        /// <summary>
        /// Published when a music context transition should occur.
        /// Published by: FeedbackOrchestrator, LevelFlowManager
        /// Consumed by: MusicController.
        /// </summary>
        public struct MusicContextChangedEvent
        {
            /// <summary>"Menu", "Market", "Kitchen", "Victory", "Defeat".</summary>
            public string Context;
            /// <summary>Crossfade duration in seconds.</summary>
            public float CrossfadeDuration;
        }

        #endregion

        #region Progress Reset Events

        /// <summary>
        /// Fired after all player progress has been reset to defaults.
        /// Published by: SettingsScreenUI (after calling all ResetToDefault methods)
        /// Consumed by: Any UI or system that caches progress data and needs to refresh.
        /// </summary>
        public struct ProgressResetEvent { }

        #endregion

        #region Sprint 15 - Cloud Save Events

        /// <summary>
        /// Fired when a cloud sync operation begins (offline queue replay).
        /// Published by: CloudSaveManager
        /// Consumed by: UIManager (sync indicator).
        /// </summary>
        public struct CloudSyncStartedEvent { }

        /// <summary>
        /// Fired when a cloud sync operation completes.
        /// Published by: CloudSaveManager
        /// Consumed by: UIManager (sync indicator).
        /// </summary>
        public struct CloudSyncCompletedEvent
        {
            /// <summary>Whether all queued actions were successfully synced.</summary>
            public bool Success;
            /// <summary>Number of actions still remaining in the queue.</summary>
            public int QueuedActionsRemaining;
        }

        /// <summary>
        /// Fired when network connectivity state changes.
        /// Published by: CloudSaveManager
        /// Consumed by: UIManager (online/offline indicator), economy managers.
        /// </summary>
        public struct ConnectionStateChangedEvent
        {
            /// <summary>True if the server is now reachable.</summary>
            public bool IsOnline;
        }

        /// <summary>
        /// Fired when a guest player should be prompted to link their account.
        /// Published by: LevelFlowManager (after level 5 completion for guests).
        /// Consumed by: UIManager (account link popup).
        /// </summary>
        public struct AccountLinkPromptEvent
        {
            /// <summary>The player's current level number.</summary>
            public int PlayerLevel;
        }

        /// <summary>
        /// Bridge event for Economy managers to request sync actions
        /// without directly referencing the Network assembly.
        /// Published by: CaurisManager, DailyRewardManager, CreditMamieManager, InventoryManager, IAPManager, VIPManager
        /// Consumed by: CloudSaveManager
        /// </summary>
        public struct EconomySyncRequestEvent
        {
            /// <summary>
            /// Matches SyncActionType enum:
            /// 0=LevelEnd, 1=Purchase, 2=DailyReward, 3=CreditMamie, 4=AdReward,
            /// 5=IAPReceipt, 6=VipDailyBonus, 7=VipWeeklyLegendary, 8=CinetPayInitiate.
            /// </summary>
            public int ActionType;
            /// <summary>JSON-serialized payload for the action.</summary>
            public string Payload;
        }

        #endregion

        #region Sprint 16 - Social Events

        /// <summary>
        /// Fired when the friends list is refreshed from the server.
        /// Published by: FriendManager
        /// Consumed by: FriendsScreenUI, MainMenuUI (badge).
        /// </summary>
        public struct FriendsListChangedEvent
        {
            public int FriendCount;
            public int PendingRequestCount;
        }

        /// <summary>
        /// Fired when a friend request is received or status changes.
        /// Published by: FriendManager
        /// Consumed by: FriendsScreenUI, MainMenuUI (notification badge).
        /// </summary>
        public struct FriendRequestReceivedEvent
        {
            public string FriendName;
        }

        /// <summary>
        /// Fired when life gifts are received from friends.
        /// Published by: LifeGiftManager
        /// Consumed by: FriendsScreenUI (badge), LivesDisplayUI.
        /// </summary>
        public struct LivesReceivedEvent
        {
            public int Count;
        }

        /// <summary>
        /// Fired when a life is successfully sent to a friend.
        /// Published by: LifeGiftManager
        /// Consumed by: FriendsScreenUI (button state update).
        /// </summary>
        public struct LifeSentEvent
        {
            public string FriendName;
            public bool Success;
        }

        /// <summary>
        /// Fired when leaderboard data is refreshed.
        /// Published by: LeaderboardManager
        /// Consumed by: LeaderboardScreenUI.
        /// </summary>
        public struct LeaderboardUpdatedEvent
        {
            public string LeaderboardType;
        }

        /// <summary>
        /// Fired when a challenge is received from a friend.
        /// Published by: FriendManager
        /// Consumed by: ChallengePopupUI.
        /// </summary>
        public struct ChallengeReceivedEvent
        {
            public string FriendName;
            public int LevelNumber;
            public string ChallengerName;
        }

        /// <summary>
        /// Fired when a challenge is completed (with score comparison and reward).
        /// Published by: ChallengeManager
        /// Consumed by: ChallengePopupUI.
        /// </summary>
        public struct ChallengeCompletedEvent
        {
            public bool Won;
            public int PlayerScore;
            public int ChallengerScore;
            public string ChallengerName;
            public int RewardCauris;
        }

        /// <summary>
        /// Fired when an FCM push notification is received while app is open.
        /// Published by: PushNotificationManager
        /// Consumed by: FriendsScreenUI, ChallengePopupUI, LeaderboardScreenUI.
        /// </summary>
        public struct PushNotificationReceivedEvent
        {
            public string Type;
            public string Title;
            public string Body;
            public string Screen;
        }

        /// <summary>
        /// Fired when the player's leaderboard rank changes (surpassed by another player).
        /// Published by: PushNotificationManager
        /// Consumed by: LeaderboardScreenUI.
        /// </summary>
        public struct RankSurpassedEvent
        {
            public string SurpasserName;
            public int NewRank;
        }

        /// <summary>
        /// Fired when pending life gifts count changes (for HUD badge).
        /// Published by: LifeGiftManager
        /// Consumed by: MapHudUI (life badge).
        /// </summary>
        public struct PendingLivesCountChangedEvent
        {
            public int Count;
        }

        #endregion

        #region Sprint 17 - Monetisation Events

        /// <summary>
        /// Fired when an IAP purchase completes successfully (before server validation).
        /// Published by: IAPManager
        /// Consumed by: ShopScreenUI, CloudSaveManager.
        /// </summary>
        public struct IAPPurchaseCompletedEvent
        {
            public string ProductId;
            public int CaurisGranted;
            public bool IsSubscription;
        }

        /// <summary>
        /// Fired when an IAP purchase fails.
        /// Published by: IAPManager
        /// Consumed by: ShopScreenUI (show error).
        /// </summary>
        public struct IAPPurchaseFailedEvent
        {
            public string ProductId;
            public string ErrorMessage;
        }

        /// <summary>
        /// Fired when a rewarded ad is fully watched and reward granted.
        /// Published by: AdManager
        /// Consumed by: UI (show reward animation).
        /// </summary>
        public struct RewardedAdCompletedEvent
        {
            /// <summary>"Cauris" or "Life".</summary>
            public string RewardType;
            public int Amount;
        }

        /// <summary>
        /// Fired when the player watches a rewarded ad for free ingredients during kitchen.
        /// Published by: AdManager (when reward type is Ingredients)
        /// Consumed by: KitchenGameManager (inject ingredients on grid).
        /// </summary>
        public struct AdRewardIngredientsEvent { }

        /// <summary>
        /// Fired when an interstitial ad finishes showing.
        /// Published by: AdManager
        /// Consumed by: LevelFlowManager (resume flow).
        /// </summary>
        public struct InterstitialShownEvent { }

        /// <summary>
        /// Fired when VIP status changes (activated, expired, synced from server).
        /// Published by: VIPManager
        /// Consumed by: AdManager (skip interstitials), ShopScreenUI, MainMenuUI (badge).
        /// </summary>
        public struct VIPStatusChangedEvent
        {
            public bool IsVip;
            public string ExpiresAt;
        }

        /// <summary>
        /// Fired when the shop screen should open (from various entry points).
        /// Published by: MainMenuUI, NoLivesPopupUI, DefeatScreenUI
        /// Consumed by: ShopScreenUI.
        /// </summary>
        public struct OpenShopEvent
        {
            /// <summary>Which tab to open: "Cauris", "PowerUps", "VIP", "Cosmetics".</summary>
            public string TabName;
        }

        /// <summary>
        /// Fired when a CinetPay payment status is received.
        /// Published by: CloudSaveManager (webhook polling / push)
        /// Consumed by: ShopScreenUI, PaymentMethodPopupUI.
        /// </summary>
        public struct MobileMoneyPaymentStatusEvent
        {
            public string TransactionId;
            /// <summary>"pending", "completed", "failed".</summary>
            public string Status;
            public int CaurisGranted;
        }

        #endregion

        #region Sprint 18 - Seasonal Events

        /// <summary>
        /// Fired when the active events list is refreshed from the server.
        /// Published by: EventManager
        /// Consumed by: MainMenuUI (event banner), EventBannerUI.
        /// </summary>
        public struct EventsListUpdatedEvent
        {
            /// <summary>Number of currently active events.</summary>
            public int ActiveEventCount;
        }

        /// <summary>
        /// Fired when player progress on an event updates.
        /// Published by: EventManager
        /// Consumed by: EventBannerUI.
        /// </summary>
        public struct EventProgressUpdatedEvent
        {
            /// <summary>Unique event key identifier.</summary>
            public string EventKey;
            /// <summary>Current progress value.</summary>
            public int CurrentProgress;
            /// <summary>Target progress to claim reward.</summary>
            public int TargetProgress;
            /// <summary>Whether a reward is available to claim.</summary>
            public bool CanClaim;
        }

        /// <summary>
        /// Fired when an event reward is successfully claimed.
        /// Published by: EventManager
        /// Consumed by: EventBannerUI, MainMenuUI.
        /// </summary>
        public struct EventRewardClaimedEvent
        {
            /// <summary>Unique event key identifier.</summary>
            public string EventKey;
            /// <summary>Cauris amount awarded.</summary>
            public int CaurisAwarded;
            /// <summary>Item awarded (null if cauris only).</summary>
            public string ItemAwarded;
        }

        #endregion

        #region Sprint 19 - Star Progress Events

        /// <summary>
        /// Fired every 0.5s during the Kitchen phase with current star-tracking metrics.
        /// Published by: KitchenGameManager
        /// Consumed by: StarProgressUI (real-time star HUD).
        /// </summary>
        public struct StarProgressUpdatedEvent
        {
            /// <summary>Time-weighted average fire gauge value so far (0-100).</summary>
            public float AverageFireValue;
            /// <summary>Number of cascade chains with depth >= 3 so far.</summary>
            public int CascadeX3Count;
        }

        #endregion

        #region VFX Events

        /// <summary>
        /// Fired when a screen flash effect should be displayed.
        /// Published by: VFX controllers (DishCompleteVFX, ExplosionVFX)
        /// Consumed by: ScreenFlash.
        /// </summary>
        public struct ScreenFlashEvent
        {
            /// <summary>Flash color (white for impact, gold for celebration).</summary>
            public Color FlashColor;
            /// <summary>Peak alpha of the flash overlay.</summary>
            public float Alpha;
            /// <summary>Duration of the fade out.</summary>
            public float Duration;
        }

        /// <summary>
        /// Fired when border glow intensity should change (cascade feedback).
        /// Published by: CascadeController
        /// Consumed by: ScreenBorderGlow.
        /// </summary>
        public struct BorderGlowEvent
        {
            /// <summary>Cascade depth driving the glow intensity.</summary>
            public int CascadeDepth;
            /// <summary>Whether the cascade has ended (reset glow).</summary>
            public bool IsEnded;
        }

        /// <summary>
        /// Fired by TileView at the start of its JuiceBurst animation, so the VFX
        /// layer can spawn a per-tile shockwave + spark fan in world space.
        /// Decouples Gameplay assembly from VFX (Assembly-CSharp).
        /// Published by: TileView.AnimateMatchBurst()
        /// Consumed by: MatchBurstFX
        /// </summary>
        public struct TileBurstEvent
        {
            /// <summary>World position of the destroyed tile.</summary>
            public Vector3 WorldPosition;
            /// <summary>Tile's sprite tint at burst time (drives spark color).</summary>
            public Color TileColor;
        }

        #endregion

        #region Map Screen Events (World-Class Map Upgrade)

        /// <summary>
        /// Fired when the map screen is shown or hidden.
        /// Published by: MapScreenManager
        /// Consumed by: UIManager, AudioManager (map ambient music).
        /// </summary>
        public struct MapScreenEvent
        {
            /// <summary>True if the map screen is now showing, false if hiding.</summary>
            public bool IsShowing;
        }

        /// <summary>
        /// Fired when the player scrolls or navigates to a different zone on the map.
        /// Published by: CoteIvoireMapUI (scroll/snap system)
        /// Consumed by: MapZoneLabelUI, MapBackgroundUI, AudioManager (zone ambient change).
        /// </summary>
        public struct MapZoneChangedEvent
        {
            /// <summary>Index of the zone the player was previously viewing.</summary>
            public int PreviousZoneIndex;
            /// <summary>Index of the zone the player is now viewing.</summary>
            public int NewZoneIndex;
        }

        /// <summary>
        /// Fired when a star reveal animation should play on a map node (after level completion).
        /// Published by: MapNodeUI (star animation sequence)
        /// Consumed by: MapParticleController, AudioManager (star ding SFX).
        /// </summary>
        public struct MapStarRevealedEvent
        {
            /// <summary>Level number of the node where the star is revealed.</summary>
            public int NodeLevel;
            /// <summary>Which star is being revealed (0, 1, or 2 for first, second, third).</summary>
            public int StarIndex;
        }

        /// <summary>
        /// Fired when all levels in a zone are completed (all nodes have at least 1 star).
        /// Published by: MapZoneController
        /// Consumed by: MapZoneCelebrationUI, AudioManager (fanfare), AnalyticsManager.
        /// </summary>
        public struct MapZoneCompletedEvent
        {
            /// <summary>Index of the completed zone.</summary>
            public int ZoneIndex;
            /// <summary>Total stars earned across all levels in this zone.</summary>
            public int TotalStarsInZone;
        }

        /// <summary>
        /// Published when the player taps the Daily Reward button on the hub map.
        /// DailyRewardPopupUI subscribes and shows the popup.
        /// </summary>
        public struct DailyRewardRequestEvent { }

        #endregion

        #region Performance & Adaptive Quality Events

        /// <summary>
        /// Fired when the adaptive quality tier changes at runtime due to FPS monitoring.
        /// Published by: AdaptiveQualityManager
        /// Consumed by: VFXPoolManager (particle multiplier), FeedbackOrchestrator (shake intensity),
        ///              AudioManager (reduce concurrent SFX), UIManager (toggle post-process indicators).
        /// </summary>
        public struct AdaptiveQualityChangedEvent
        {
            /// <summary>Previous quality tier (0=Low, 1=Medium, 2=High).</summary>
            public int PreviousTier;
            /// <summary>New quality tier (0=Low, 1=Medium, 2=High).</summary>
            public int NewTier;
            /// <summary>New particle count multiplier (0.25, 0.5, or 1.0).</summary>
            public float ParticleMultiplier;
            /// <summary>New camera shake intensity multiplier (0.25, 0.6, or 1.0).</summary>
            public float ShakeMultiplier;
            /// <summary>Whether post-processing effects should be enabled.</summary>
            public bool PostProcessEnabled;
            /// <summary>Whether shadows should be rendered.</summary>
            public bool ShadowsEnabled;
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
