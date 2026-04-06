using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Orchestrates tutorial steps during gameplay.
    /// Filters steps by the current phase (Market / Kitchen), shows them sequentially,
    /// and publishes <see cref="GameEvents.TutorialStepChangedEvent"/> for UI consumption.
    ///
    /// Supports:
    /// - Targeted spotlight (via targetId → SpotlightTargetRegistry)
    /// - Input gating (blockInputOutsideTarget)
    /// - Required actions (Tap, Swipe, WaitForMatch)
    /// - Skip via TutorialSkipRequestedEvent
    /// - Persistence via PlayerPrefs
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
        private bool _waitingForAction;
        private TutorialActionType _waitingActionType;
        private Coroutine _autoAdvanceCoroutine;
        private int _levelNumber;

        private const string PREF_TUTORIAL_COMPLETE = "TutorialLevel_{0}_Complete";

        #endregion

        #region Properties

        public bool IsActive => _isActive;
        public bool IsWaitingForMatch => _waitingForAction && _waitingActionType == TutorialActionType.WaitForMatch;
        public int CurrentStepIndex => _currentStepIndex;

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
            GameEvents.Subscribe<GameEvents.TutorialSkipRequestedEvent>(OnSkipRequested);
            GameEvents.Subscribe<GameEvents.TutorialTapEvent>(OnTapReceived);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.TutorialSkipRequestedEvent>(OnSkipRequested);
            GameEvents.Unsubscribe<GameEvents.TutorialTapEvent>(OnTapReceived);
            StopAutoAdvance();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the full tutorial step list and level number for persistence.
        /// Call this before <see cref="StartPhase"/>.
        /// </summary>
        public void SetSteps(List<TutorialStep> steps, int levelNumber = 0)
        {
            _steps = steps;
            _levelNumber = levelNumber;
            LogDebug($"SetSteps: received {(steps != null ? steps.Count : 0)} steps for level {levelNumber}");
        }

        /// <summary>
        /// Checks if the tutorial for the given level has already been completed.
        /// </summary>
        public static bool IsTutorialCompleted(int levelNumber)
        {
            return PlayerPrefs.GetInt(string.Format(PREF_TUTORIAL_COMPLETE, levelNumber), 0) == 1;
        }

        /// <summary>
        /// Filters steps for the given phase and starts showing them sequentially.
        /// Skips if the tutorial for this level is already completed.
        /// </summary>
        public void StartPhase(string phase)
        {
            // Check persistence — don't re-show completed tutorials
            if (_levelNumber > 0 && IsTutorialCompleted(_levelNumber))
            {
                LogDebug($"StartPhase({phase}): tutorial already completed for level {_levelNumber}, skipping");
                return;
            }

            _currentPhase = phase;
            FilterStepsForPhase(phase);

            if (_filteredSteps == null || _filteredSteps.Count == 0)
            {
                LogDebug($"StartPhase({phase}): no steps for this phase, skipping");
                return;
            }

            _isActive = true;
            _currentStepIndex = 0;
            _waitingForAction = false;

            LogDebug($"StartPhase({phase}): {_filteredSteps.Count} steps to show");
            ShowCurrentStep();
        }

        /// <summary>
        /// Advances to the next tutorial step. If the current step was the last one,
        /// calls <see cref="EndPhase"/>.
        /// </summary>
        public void AdvanceStep()
        {
            if (!_isActive) return;

            StopAutoAdvance();
            _waitingForAction = false;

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
        /// Called when the player performs a match. Advances if waiting for WaitForMatch.
        /// </summary>
        public void OnMatchMade()
        {
            if (!_isActive || !_waitingForAction) return;
            if (_waitingActionType != TutorialActionType.WaitForMatch) return;

            LogDebug("OnMatchMade: match detected while waiting, advancing");
            AdvanceStep();
        }

        /// <summary>
        /// Called when the player performs a swipe. Advances if waiting for Swipe.
        /// </summary>
        public void OnSwipeMade()
        {
            if (!_isActive || !_waitingForAction) return;
            if (_waitingActionType != TutorialActionType.Swipe) return;

            LogDebug("OnSwipeMade: swipe detected while waiting, advancing");
            AdvanceStep();
        }

        /// <summary>
        /// Called when the player taps a specific target. Advances if waiting for Tap.
        /// </summary>
        public void OnTargetTapped(string targetId)
        {
            if (!_isActive || !_waitingForAction) return;
            if (_waitingActionType != TutorialActionType.Tap) return;

            var step = CurrentStep;
            if (step != null && step.targetId == targetId)
            {
                LogDebug($"OnTargetTapped: tapped {targetId}, advancing");
                AdvanceStep();
            }
        }

        public void EndPhase()
        {
            StopAutoAdvance();

            _isActive = false;
            _waitingForAction = false;
            _currentStepIndex = -1;

            // Always resume gameplay when the tutorial phase ends
            PublishPause(false);

            LogDebug($"EndPhase({_currentPhase}): tutorial phase complete");

            GameEvents.Publish(new GameEvents.TutorialStepChangedEvent
            {
                StepIndex = -1,
                StepMessage = "",
                IsLastStep = true
            });
        }

        /// <summary>
        /// Publishes a TutorialPauseEvent only if the state actually changed,
        /// avoiding spurious pause/resume calls on every step.
        /// </summary>
        private bool _isPausedActive;
        private void PublishPause(bool paused)
        {
            if (_isPausedActive == paused) return;
            _isPausedActive = paused;
            LogDebug($"PublishPause({paused})");
            GameEvents.Publish(new GameEvents.TutorialPauseEvent { IsPaused = paused });
        }

        /// <summary>
        /// Marks the tutorial as fully complete for this level.
        /// Saves completion to PlayerPrefs.
        /// </summary>
        public void CompleteTutorial()
        {
            if (_isActive)
                EndPhase();

            // Persist completion
            if (_levelNumber > 0)
            {
                PlayerPrefs.SetInt(string.Format(PREF_TUTORIAL_COMPLETE, _levelNumber), 1);
                PlayerPrefs.Save();
                LogDebug($"CompleteTutorial: level {_levelNumber} tutorial marked complete in PlayerPrefs");
            }

            LogDebug("CompleteTutorial: marking tutorial as complete");

            var levelManagerGo = GameObject.Find("LevelManager");
            if (levelManagerGo != null)
            {
                levelManagerGo.SendMessage(
                    "MarkTutorialCompleted",
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Skips all remaining steps and completes the tutorial.
        /// </summary>
        public void SkipTutorial()
        {
            LogDebug("SkipTutorial: player requested skip");
            CompleteTutorial();
        }

        #endregion

        #region Private Methods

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
                     $"(action={step.requiredAction}, target={step.targetId}, block={step.blockInputOutsideTarget}, isLast={isLast})");

            // Optional: rebuild the kitchen grid from the authored layout before this step.
            // Used between filler tutorial sections so each lesson starts with a clean cluster.
            if (step.resetGridBefore)
            {
                LogDebug("ShowCurrentStep: requesting tutorial grid reset");
                GameEvents.Publish(new GameEvents.TutorialGridResetRequestedEvent());
            }

            GameEvents.Publish(new GameEvents.TutorialStepChangedEvent
            {
                StepIndex = _currentStepIndex,
                StepMessage = step.message,
                IsLastStep = isLast,
                TargetId = step.targetId ?? "",
                ShowPointer = step.showPointer,
                BlockInputOutsideTarget = step.blockInputOutsideTarget,
                TextPosition = (int)step.textPosition,
                RequiredAction = (int)step.requiredAction
            });

            // Pause gameplay timers (e.g. fire gauge) during reading steps.
            // Auto-advance steps are short "encouragement" messages that shouldn't pause,
            // so the player isn't forced to stop mid-action. All other steps pause gameplay
            // until the player taps/swipes/matches to advance.
            bool shouldPause = !step.autoAdvance;
            // Exception: WaitForMatch steps must NOT pause — the player needs the timer
            // to detect their match attempt, and fire gauge pressure is part of the lesson.
            // …unless the step opts in to keepPausedDuringAction (used for tutorial-only matches
            // where the player should not feel pressured by the fire gauge while learning).
            if (step.requiredAction == TutorialActionType.WaitForMatch
                || step.requiredAction == TutorialActionType.Swipe)
            {
                shouldPause = step.keepPausedDuringAction;
            }
            PublishPause(shouldPause);

            // Set up advancement behavior based on requiredAction
            if (step.requiredAction != TutorialActionType.None)
            {
                _waitingForAction = true;
                _waitingActionType = step.requiredAction;
            }
            else
            {
                _waitingForAction = false;
            }

            if (step.autoAdvance)
            {
                StopAutoAdvance();
                _autoAdvanceCoroutine = StartCoroutine(AutoAdvanceCoroutine(step.autoAdvanceDelay));
            }
        }

        private IEnumerator AutoAdvanceCoroutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _autoAdvanceCoroutine = null;
            AdvanceStep();
        }

        private void StopAutoAdvance()
        {
            if (_autoAdvanceCoroutine != null)
            {
                StopCoroutine(_autoAdvanceCoroutine);
                _autoAdvanceCoroutine = null;
            }
        }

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
                    _filteredSteps.Add(_steps[i]);
            }
        }

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
                Debug.Log($"[TutorialManager] {message}");
        }

        #endregion

        #region Event Handlers

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (_waitingForAction && _waitingActionType == TutorialActionType.WaitForMatch)
                OnMatchMade();
        }

        private void OnSkipRequested(GameEvents.TutorialSkipRequestedEvent evt)
        {
            if (_isActive)
                SkipTutorial();
        }

        private void OnTapReceived(GameEvents.TutorialTapEvent evt)
        {
            if (!_isActive) return;

            // If waiting for a specific action (match, swipe, tap target), ignore generic taps
            if (_waitingForAction)
            {
                LogDebug("OnTapReceived: ignoring tap, waiting for specific action");
                return;
            }

            LogDebug("OnTapReceived: advancing step");
            AdvanceStep();
        }

        #endregion
    }
}
