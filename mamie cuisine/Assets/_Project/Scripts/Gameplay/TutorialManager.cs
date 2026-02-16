using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Serializable definition of a single tutorial step.
    /// Each step defines a message, phase filter, and advancement behavior.
    /// </summary>
    [System.Serializable]
    public class TutorialStep
    {
        [Tooltip("Text message to display to the player.")]
        public string message;

        [Tooltip("Phase filter: 'Market' or 'Kitchen'. Step only shown during matching phase.")]
        public string phase;

        [Tooltip("Show spotlight highlight on the grid area.")]
        public bool highlightGrid;

        [Tooltip("Show animated hand pointer.")]
        public bool showPointer;

        [Tooltip("Wait for the player to make a match before advancing.")]
        public bool waitForMatch;

        [Tooltip("Automatically advance to next step after delay.")]
        public bool autoAdvance;

        [Tooltip("Seconds before auto-advancing (if autoAdvance is true).")]
        public float autoAdvanceDelay = 3f;
    }

    /// <summary>
    /// Orchestrates tutorial steps during gameplay.
    /// Filters steps by the current phase (Market / Kitchen), shows them sequentially,
    /// and publishes <see cref="GameEvents.TutorialStepChangedEvent"/> for UI consumption.
    ///
    /// This is a scene-specific MonoBehaviour (not a Singleton).
    /// Attach it to the level root or a dedicated Tutorial GameObject.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;

        private List<TutorialStep> _steps;
        private List<TutorialStep> _filteredSteps;
        private int _currentStepIndex = -1;
        private string _currentPhase;
        private bool _isActive;
        private bool _waitingForMatch;
        private Coroutine _autoAdvanceCoroutine;

        #endregion

        #region Properties

        /// <summary>Whether the tutorial is currently running.</summary>
        public bool IsActive => _isActive;

        /// <summary>Whether the tutorial is waiting for the player to make a match before advancing.</summary>
        public bool IsWaitingForMatch => _waitingForMatch;

        /// <summary>Index of the current step within the filtered list (-1 = not started).</summary>
        public int CurrentStepIndex => _currentStepIndex;

        /// <summary>
        /// Returns the current filtered tutorial step, or null if the tutorial
        /// is not active or the index is out of range.
        /// </summary>
        public TutorialStep CurrentStep
        {
            get
            {
                if (_filteredSteps != null
                    && _currentStepIndex >= 0
                    && _currentStepIndex < _filteredSteps.Count)
                {
                    return _filteredSteps[_currentStepIndex];
                }
                return null;
            }
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            StopAutoAdvance();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the full tutorial step list for this level.
        /// Call this before <see cref="StartPhase"/> to configure which steps are available.
        /// </summary>
        /// <param name="steps">Complete list of tutorial steps for the current level.</param>
        public void SetSteps(List<TutorialStep> steps)
        {
            _steps = steps;
            LogDebug($"SetSteps: received {(steps != null ? steps.Count : 0)} steps");
        }

        /// <summary>
        /// Filters steps for the given phase and starts showing them sequentially.
        /// If no steps match the phase, the tutorial does not activate for this phase.
        /// </summary>
        /// <param name="phase">"Market" or "Kitchen".</param>
        public void StartPhase(string phase)
        {
            _currentPhase = phase;
            FilterStepsForPhase(phase);

            if (_filteredSteps == null || _filteredSteps.Count == 0)
            {
                LogDebug($"StartPhase({phase}): no steps for this phase, skipping");
                return;
            }

            _isActive = true;
            _currentStepIndex = 0;
            _waitingForMatch = false;

            LogDebug($"StartPhase({phase}): {_filteredSteps.Count} steps to show");
            ShowCurrentStep();
        }

        /// <summary>
        /// Advances to the next tutorial step. If the current step was the last one,
        /// calls <see cref="EndPhase"/>. Typically called by the UI when the player taps.
        /// </summary>
        public void AdvanceStep()
        {
            if (!_isActive) return;

            StopAutoAdvance();
            _waitingForMatch = false;

            _currentStepIndex++;

            if (_currentStepIndex >= _filteredSteps.Count)
            {
                EndPhase();
                return;
            }

            LogDebug($"AdvanceStep: now on step {_currentStepIndex}/{_filteredSteps.Count}");
            ShowCurrentStep();
        }

        /// <summary>
        /// Called by the game when a match is detected.
        /// If the tutorial is waiting for a match, this advances to the next step.
        /// </summary>
        public void OnMatchMade()
        {
            if (!_isActive || !_waitingForMatch) return;

            LogDebug("OnMatchMade: match detected while waiting, advancing");
            AdvanceStep();
        }

        /// <summary>
        /// Ends the current phase tutorial. Publishes a final
        /// <see cref="GameEvents.TutorialStepChangedEvent"/> with StepIndex = -1.
        /// </summary>
        public void EndPhase()
        {
            StopAutoAdvance();

            _isActive = false;
            _waitingForMatch = false;
            _currentStepIndex = -1;

            LogDebug($"EndPhase({_currentPhase}): tutorial phase complete");

            GameEvents.Publish(new GameEvents.TutorialStepChangedEvent
            {
                StepIndex = -1,
                StepMessage = "",
                IsLastStep = true
            });
        }

        /// <summary>
        /// Marks the tutorial as fully complete for this level.
        /// If a LevelManager exists in the scene, calls MarkTutorialCompleted on it
        /// via SendMessage to avoid hard coupling.
        /// </summary>
        public void CompleteTutorial()
        {
            if (_isActive)
            {
                EndPhase();
            }

            LogDebug("CompleteTutorial: marking tutorial as complete");

            // Attempt to notify a LevelManager if one exists in the scene.
            // Uses SendMessage to avoid a hard dependency on a class that may
            // not yet exist in the codebase.
            var levelManagerGo = GameObject.Find("LevelManager");
            if (levelManagerGo != null)
            {
                levelManagerGo.SendMessage(
                    "MarkTutorialCompleted",
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Shows the current filtered step by publishing a
        /// <see cref="GameEvents.TutorialStepChangedEvent"/>.
        /// Sets up waitForMatch and autoAdvance behavior as configured on the step.
        /// </summary>
        private void ShowCurrentStep()
        {
            if (_filteredSteps == null
                || _currentStepIndex < 0
                || _currentStepIndex >= _filteredSteps.Count)
            {
                return;
            }

            TutorialStep step = _filteredSteps[_currentStepIndex];
            bool isLast = _currentStepIndex >= _filteredSteps.Count - 1;

            LogDebug($"ShowCurrentStep [{_currentStepIndex}]: \"{step.message}\" " +
                     $"(waitForMatch={step.waitForMatch}, autoAdvance={step.autoAdvance}, isLast={isLast})");

            GameEvents.Publish(new GameEvents.TutorialStepChangedEvent
            {
                StepIndex = _currentStepIndex,
                StepMessage = step.message,
                IsLastStep = isLast
            });

            // Set up advancement behavior
            if (step.waitForMatch)
            {
                _waitingForMatch = true;
            }

            if (step.autoAdvance)
            {
                StopAutoAdvance();
                _autoAdvanceCoroutine = StartCoroutine(AutoAdvanceCoroutine(step.autoAdvanceDelay));
            }
        }

        /// <summary>
        /// Waits for the specified delay, then advances to the next step.
        /// </summary>
        /// <param name="delay">Seconds to wait before advancing.</param>
        private IEnumerator AutoAdvanceCoroutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _autoAdvanceCoroutine = null;
            AdvanceStep();
        }

        /// <summary>
        /// Stops the auto-advance coroutine if one is currently running.
        /// </summary>
        private void StopAutoAdvance()
        {
            if (_autoAdvanceCoroutine != null)
            {
                StopCoroutine(_autoAdvanceCoroutine);
                _autoAdvanceCoroutine = null;
            }
        }

        /// <summary>
        /// Filters the full step list to only include steps whose phase matches the given phase.
        /// </summary>
        /// <param name="phase">The phase to filter by ("Market" or "Kitchen").</param>
        private void FilterStepsForPhase(string phase)
        {
            if (_steps == null)
            {
                _filteredSteps = new List<TutorialStep>();
                return;
            }

            _filteredSteps = new List<TutorialStep>();
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i].phase == phase)
                {
                    _filteredSteps.Add(_steps[i]);
                }
            }
        }

        /// <summary>
        /// Logs a debug message with the [TutorialManager] prefix when debug logging is enabled.
        /// </summary>
        /// <param name="message">The message to log.</param>
        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[TutorialManager] {message}");
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handler for <see cref="GameEvents.MatchDetectedEvent"/>.
        /// Delegates to <see cref="OnMatchMade"/> when waiting for a match.
        /// </summary>
        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (_waitingForMatch)
            {
                OnMatchMade();
            }
        }

        #endregion
    }
}
