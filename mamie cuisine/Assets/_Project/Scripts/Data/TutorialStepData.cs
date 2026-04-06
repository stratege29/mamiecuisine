using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// Type of action the player must perform to advance a tutorial step.
    /// </summary>
    public enum TutorialActionType
    {
        /// <summary>Tap anywhere or auto-advance to continue.</summary>
        None,
        /// <summary>Tap a specific UI target to continue.</summary>
        Tap,
        /// <summary>Perform a swipe on the grid to continue.</summary>
        Swipe,
        /// <summary>Wait for the player to complete a match.</summary>
        WaitForMatch
    }

    /// <summary>
    /// Position of the tutorial text bubble relative to the spotlight target.
    /// </summary>
    public enum TutorialTextPosition
    {
        Auto = 0,
        Top = 1,
        Bottom = 2,
        Center = 3
    }

    /// <summary>
    /// Serializable definition of a single tutorial step.
    /// Each step defines a message, phase filter, target, required action, and advancement behavior.
    /// Lives in MamieCuisine.Data to avoid circular assembly dependencies.
    /// </summary>
    [System.Serializable]
    public class TutorialStep
    {
        [Tooltip("Text message to display to the player (Mamie dialogue).")]
        public string message;

        [Tooltip("Phase filter: 'Market' or 'Kitchen'. Step only shown during matching phase.")]
        public string phase;

        [Tooltip("Action the player must perform to advance this step.")]
        public TutorialActionType requiredAction;

        [Tooltip("ID of the RectTransform to spotlight (matched via SpotlightTargetRegistry). Empty = no spotlight.")]
        public string targetId;

        [Tooltip("Position of the tutorial text relative to the spotlight target.")]
        public TutorialTextPosition textPosition;

        [Tooltip("Block input outside the spotlighted target area.")]
        public bool blockInputOutsideTarget;

        [Tooltip("Show animated hand pointer on the target.")]
        public bool showPointer;

        [Tooltip("Automatically advance to next step after delay.")]
        public bool autoAdvance;

        [Tooltip("Seconds before auto-advancing (if autoAdvance is true).")]
        public float autoAdvanceDelay = 3f;

        [Tooltip("Show spotlight highlight on the grid area (legacy fallback when targetId is empty).")]
        public bool highlightGrid;

        [Tooltip("If true, fully reset the kitchen grid (re-apply tutorial layout) when entering this step. " +
                 "Use to give the player a fresh cluster between filler tutorials so cascades from the previous match don't scramble the next lesson.")]
        public bool resetGridBefore;

        [Tooltip("If true and requiredAction is WaitForMatch/Swipe, keep gameplay timers PAUSED during the action. " +
                 "Use for tutorial-only matches where the player should not feel pressured by the fire gauge while learning.")]
        public bool keepPausedDuringAction;
    }
}
