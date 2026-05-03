using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Couche 1 - Voix invisible: plays Mamie voice comments during gameplay.
    /// Listens to gameplay events (matches, combos, fire gauge, dish production, failure, inactivity)
    /// and triggers contextual voice phrases with cooldown and random variation.
    ///
    /// Triggers:
    /// - BonCoup: after a recipe match
    /// - Combo: after cascade x3+
    /// - FeuBaisse: when fire drops below threshold
    /// - PlatProduit: when a dish is produced
    /// - Echec: on level failure
    /// - Inactivite: after 3s of no input
    ///
    /// Cooldown: 15-20 seconds between comments (configurable).
    /// Each trigger has 2-3 phrase alternatives selected randomly.
    /// </summary>
    public class VoiceManager : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Configuration")]
        [SerializeField] [Tooltip("Current Mamie data for voice phrases")]
        private SO_MamieData _currentMamie;

        [SerializeField] [Tooltip("Current dish — dish-specific phrases take priority over generic Mamie ones")]
        private SO_DishData _currentDish;

        [SerializeField] [Tooltip("AudioSource for voice playback")]
        private AudioSource _voiceAudioSource;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private float _lastCommentTime = -100f;
        private float _lastInputTime;
        private bool _inactivityTriggered;
        private bool _isActive;
        private bool _fireLowTriggered;
        private bool _tutorialActive;
        // Market state
        private string _currentStageType;
        private bool _panierMiPleinTriggered;
        private bool _coupsBasTriggered;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.LevelFailedEvent>(OnLevelFailed);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            // Market events
            GameEvents.Subscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);
            // Power-up events
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnPowerUpFailed);
            // Tutorial events — suppress voice during tutorial
            GameEvents.Subscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.LevelFailedEvent>(OnLevelFailed);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            // Market events
            GameEvents.Unsubscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);
            // Power-up events
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnPowerUpFailed);
            GameEvents.Unsubscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
        }

        private void OnTutorialPause(GameEvents.TutorialPauseEvent evt)
        {
            _tutorialActive = evt.IsPaused;
            // Reset inactivity timer so we don't trigger immediately after tutorial ends
            if (evt.IsPaused)
            {
                _inactivityTriggered = true;
            }
            else
            {
                _lastInputTime = Time.time;
                _inactivityTriggered = false;
            }
        }

        private void Update()
        {
            if (!_isActive || _currentMamie == null || _tutorialActive) return;

            // Check for inactivity
            float timeSinceInput = Time.time - _lastInputTime;
            if (timeSinceInput >= GameConstants.VOICE_INACTIVITY_THRESHOLD && !_inactivityTriggered)
            {
                _inactivityTriggered = true;
                TryTriggerComment("Inactivite");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the current Mamie for voice comments.
        /// </summary>
        public void SetCurrentMamie(SO_MamieData mamie)
        {
            _currentMamie = mamie;

            if (_enableDebugLogs && mamie != null)
            {
                Debug.Log($"[VoiceManager] Current Mamie set to: {mamie.mamieName}");
            }
        }

        /// <summary>
        /// Sets the current dish so dish-specific voice phrases take priority
        /// over generic Mamie phrases. Pass null to clear.
        /// </summary>
        public void SetCurrentDish(SO_DishData dish)
        {
            _currentDish = dish;

            if (_enableDebugLogs && dish != null)
            {
                Debug.Log($"[VoiceManager] Current dish set to: {dish.dishName}");
            }
        }

        /// <summary>
        /// Notifies the voice manager that the player has provided input.
        /// Resets the inactivity timer.
        /// </summary>
        public void RegisterInput()
        {
            _lastInputTime = Time.time;
            _inactivityTriggered = false;
        }

        /// <summary>
        /// Activates or deactivates voice comments.
        /// </summary>
        public void SetActive(bool active)
        {
            _isActive = active;
            if (active)
            {
                _lastInputTime = Time.time;
                _inactivityTriggered = false;
                _fireLowTriggered = false;
            }
        }

        #endregion

        #region Event Handlers

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            RegisterInput();

            if (_currentStageType == "Market")
            {
                // Market: caisse destroyed
                if (evt.MatchType == "CaisseDestroyed")
                {
                    TryTriggerComment("CaisseDetruite");
                }
                // Market: any normal match → "BonAchat"
                else if (!evt.IsCascade)
                {
                    TryTriggerComment("BonAchat");
                }
            }
            else
            {
                // Kitchen: recipe match comment
                if (evt.IsRecipeMatch && !evt.IsCascade)
                {
                    TryTriggerComment("BonCoup");
                }
            }
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.CascadeDepth >= GameConstants.VOICE_COMBO_THRESHOLD)
            {
                // Use market-specific combo phrase when in market
                if (_currentStageType == "Market")
                    TryTriggerComment("ComboMarket");
                else
                    TryTriggerComment("Combo");
            }
        }

        private void OnMarketBudgetChanged(GameEvents.MarketBudgetChangedEvent evt)
        {
            if (_currentStageType != "Market") return;

            // Warn when moves/budget is running low (25% remaining)
            if (!_coupsBasTriggered && evt.NormalizedRemaining <= 0.25f && evt.NormalizedRemaining > 0f)
            {
                _coupsBasTriggered = true;
                ForceComment("CoupsBas");
            }
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            if (evt.CurrentValue <= GameConstants.VOICE_FIRE_LOW_THRESHOLD && !_fireLowTriggered)
            {
                _fireLowTriggered = true;
                TryTriggerComment("FeuBaisse");
            }
            else if (evt.CurrentValue > GameConstants.VOICE_FIRE_LOW_THRESHOLD)
            {
                _fireLowTriggered = false;
            }
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            TryTriggerComment("PlatProduit");
        }

        private void OnLevelFailed(GameEvents.LevelFailedEvent evt)
        {
            // Bypass cooldown for failure comments
            ForceComment("Echec");
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType == "Kitchen" || evt.StageType == "MamieChallenge" || evt.StageType == "Market")
            {
                _currentStageType = evt.StageType;
                _panierMiPleinTriggered = false;
                _coupsBasTriggered = false;
                SetActive(true);
                if (_enableDebugLogs)
                    Debug.Log($"[VoiceManager] Activated for stage: {evt.StageType}");

            }
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            SetActive(false);
        }

        private void OnPowerUpFailed(GameEvents.PowerUpActivationFailedEvent evt)
        {
            if (evt.Reason == "PasAssezCauris")
                ForceComment("PasAssezCauris");
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            // Mid-game purchase → distinct dialogue
            if (evt.PowerUpType != null && evt.PowerUpType.StartsWith("MidGamePurchase_"))
            {
                ForceComment("PowerUpAchat");
            }
            else
            {
                // Standard power-up activation (bypass cooldown — power-ups are rare & impactful)
                ForceComment("PowerUp");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Attempts to trigger a voice comment, respecting cooldown.
        /// </summary>
        private void TryTriggerComment(string triggerType)
        {
            if (!_isActive || _currentMamie == null) return;

            // Market uses shorter cooldown (faster-paced phase)
            float cooldownMin = _currentStageType == "Market" ? 6f : GameConstants.VOICE_COOLDOWN_MIN;
            float cooldownMax = _currentStageType == "Market" ? 10f : GameConstants.VOICE_COOLDOWN_MAX;
            float cooldown = Random.Range(cooldownMin, cooldownMax);
            if (Time.time - _lastCommentTime < cooldown) return;

            PlayComment(triggerType);
        }

        /// <summary>
        /// Forces a comment to play, bypassing cooldown (used for failure).
        /// </summary>
        private void ForceComment(string triggerType)
        {
            if (_currentMamie == null) return;
            PlayComment(triggerType);
        }

        /// <summary>
        /// Selects a random phrase and publishes the voice comment event.
        /// </summary>
        private void PlayComment(string triggerType)
        {
            // Dish-specific phrases take priority over generic Mamie phrases.
            string phrase = null;
            if (_currentDish != null && triggerType == "PlatProduit")
            {
                phrase = SO_DishData.PickRandom(_currentDish.platProduitPhrases);
            }
            if (string.IsNullOrEmpty(phrase))
            {
                phrase = _currentMamie.GetRandomVoicePhrase(triggerType);
            }
            if (string.IsNullOrEmpty(phrase)) return;

            _lastCommentTime = Time.time;

            // Publish voice comment event (consumed by MamieBubbleUI + MamieGameplayReactor)
            GameEvents.Publish(new GameEvents.VoiceCommentEvent
            {
                TriggerType = triggerType,
                PhraseText = phrase,
                AudioClipKey = $"{_currentMamie.mamieName}_{triggerType}",
                MamieName = _currentMamie.mamieName
            });

            if (_enableDebugLogs)
            {
                Debug.Log($"[VoiceManager] Comment triggered: [{triggerType}] \"{phrase}\" by {_currentMamie.mamieName}");
            }
        }

        #endregion
    }
}
