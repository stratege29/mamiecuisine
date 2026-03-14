namespace MamieCuisine.Core
{
    /// <summary>
    /// Defines all possible states of the game's state machine.
    /// Managed by GameManager. Transitions publish GameStateChangedEvent.
    ///
    /// State flow:
    /// Boot -> MainMenu -> Loading -> Market -> Kitchen -> Beverage -> Results -> MainMenu
    ///                                   ^                                      |
    ///                                   +--------------------------------------+
    ///
    /// Any state can transition to Paused and back.
    /// </summary>
    public enum GameState
    {
        /// <summary>
        /// Initial state on app launch. Systems are initializing.
        /// Transitions to: MainMenu (after initialization completes).
        /// </summary>
        Boot = 0,

        /// <summary>
        /// Main menu / map screen. Player browses levels and settings.
        /// Transitions to: Loading (when a level is selected).
        /// </summary>
        MainMenu = 1,

        /// <summary>
        /// Loading screen between states. Scene loading in progress.
        /// Transitions to: Market, Kitchen, Beverage, or MainMenu.
        /// </summary>
        Loading = 2,

        /// <summary>
        /// Market stage gameplay. Match-3 to collect ingredients under budget pressure.
        /// Transitions to: Loading (going to Kitchen) or Results (on failure).
        /// </summary>
        Market = 3,

        /// <summary>
        /// Kitchen stage gameplay. Recipe-match to produce dishes with fire gauge.
        /// Transitions to: Loading (going to Beverage) or Results.
        /// </summary>
        Kitchen = 4,

        /// <summary>
        /// Beverage stage gameplay. Match-3 in shaped container with rising liquid.
        /// Replaces the former MamieChallenge stage.
        /// Transitions to: Results.
        /// </summary>
        Beverage = 5,

        /// <summary>
        /// Results screen after completing or failing a level.
        /// Shows score, stars, rewards, and Mamie dialogue.
        /// Transitions to: MainMenu or Loading (retry).
        /// </summary>
        Results = 6,

        /// <summary>
        /// Game is paused. Overlay shown. All gameplay frozen.
        /// Transitions to: any previous state (on resume).
        /// </summary>
        Paused = 7
    }
}
