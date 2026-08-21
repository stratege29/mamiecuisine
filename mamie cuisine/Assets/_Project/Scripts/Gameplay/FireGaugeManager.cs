using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages the kitchen fire gauge (0-100) that acts as a timer.
    /// Fire decays after inactivity, boosted by matches. 5 zones determine score multiplier.
    /// Fire reaching 0 = game over.
    ///
    /// Sprint 10 additions:
    ///   - Progressive decay curve: slow (0-30s), normal (30-60s), fast (60s+)
    ///   - Configurable fire_decay_speed per level via SO_LevelConfig
    ///   - Zone transition labels ("CHAUD!", "TIEDE...", "DANGER!")
    ///   - Configurable start zone
    ///
    /// Zones:
    ///   Cold (0-20):   multiplier 0x   - danger zone, 5s until game over
    ///   Tepid (20-33): multiplier 0.5x - warning zone
    ///   OK (33-50):    multiplier 1x   - default zone
    ///   Good (50-66):  multiplier 2x   - bonus zone
    ///   Hot (66-100):  multiplier 3x   - max bonus zone
    /// </summary>
    public class FireGaugeManager
    {
        // Zone thresholds
        private const float ZONE_COLD_MAX = 20f;
        private const float ZONE_TEPID_MAX = GameConstants.FIRE_ZONE_LOW;   // 33
        private const float ZONE_OK_MAX = 50f;
        private const float ZONE_GOOD_MAX = GameConstants.FIRE_ZONE_MEDIUM; // 66

        // Progressive decay curve thresholds (seconds)
        private const float DECAY_PHASE_1_END = 30f;  // 0-30s: slow
        private const float DECAY_PHASE_2_END = 60f;  // 30-60s: normal
        // 60s+: fast

        // Progressive decay multipliers
        private const float DECAY_PHASE_1_MULT = 0.8f;  // Slow
        private const float DECAY_PHASE_2_MULT = 1.0f;  // Normal
        private const float DECAY_PHASE_3_MULT = 1.5f;  // Fast

        // Cold zone danger timeout
        private const float COLD_ZONE_TIMEOUT = 5f;

        // Early warning threshold (fires before cold zone)
        private const float TEPID_WARNING_THRESHOLD = 25f;

        // State
        private float _decayMultiplier = 1f;
        private float _currentValue;
        private float _maxValue;
        private bool _isActive;
        // Pause ownership: several systems pause the gauge at once (pause menu,
        // tutorial, popups, Éventail). The gauge resumes only when EVERY owner
        // has released — a single boolean let the pause menu cancel a paid
        // Éventail freeze, or a power-up expiry un-pause a modal's freeze.
        private readonly System.Collections.Generic.HashSet<string> _pauseOwners =
            new System.Collections.Generic.HashSet<string>();
        private float _inactivityTimer;
        private float _elapsedTime;
        private bool _isDecaying;
        private string _previousZone;
        private float _coldZoneTimer;
        private bool _tepidWarningFired;

        /// <summary>Current fire gauge value (0 to FIRE_MAX).</summary>
        public float CurrentValue => _currentValue;

        /// <summary>Maximum fire gauge value.</summary>
        public float MaxValue => _maxValue;

        /// <summary>Normalized fire value (0.0 to 1.0).</summary>
        public float NormalizedValue => _maxValue > 0f ? _currentValue / _maxValue : 0f;

        /// <summary>Whether the fire gauge is actively running.</summary>
        public bool IsActive => _isActive;

        /// <summary>Whether at least one system currently pauses the gauge.</summary>
        public bool IsPaused => _pauseOwners.Count > 0;

        /// <summary>Whether the fire has been extinguished (value reached 0).</summary>
        public bool IsExtinguished => _currentValue <= 0f;

        /// <summary>Name of the current fire zone.</summary>
        public string CurrentZone => GetZoneName();

        /// <summary>Score multiplier for the current fire zone.</summary>
        public float ScoreMultiplier => GetScoreMultiplier();

        /// <summary>Total elapsed time since fire started.</summary>
        public float ElapsedTime => _elapsedTime;

        /// <summary>Multiplier applied to fire decay rate. 0.5 = half speed (tutorial). Default 1.0.</summary>
        public float DecayMultiplier
        {
            get => _decayMultiplier;
            set => _decayMultiplier = Mathf.Max(0f, value);
        }

        /// <summary>
        /// Fired every time the fire gauge value changes.
        /// Parameters: (currentValue, maxValue, zoneName)
        /// </summary>
        public System.Action<float, float, string> OnFireChanged;

        /// <summary>
        /// Fired when the fire transitions between zones.
        /// Parameter: (newZoneName)
        /// </summary>
        public System.Action<string> OnZoneChanged;

        /// <summary>Fired when fire reaches 0 (game over).</summary>
        public System.Action OnFireExtinguished;

        /// <summary>Fired when the cold zone 5s countdown begins.</summary>
        public System.Action OnColdZoneWarning;

        /// <summary>Fired when fire drops below tepid warning threshold (early warning before cold).</summary>
        public System.Action OnTepidWarning;

        /// <summary>
        /// Initializes the fire gauge to a starting value.
        /// </summary>
        /// <param name="startValue">Initial fire value (defaults to 50, OK zone).</param>
        public void Initialize(float startValue = 50f)
        {
            _maxValue = GameConstants.FIRE_MAX;
            _currentValue = Mathf.Clamp(startValue, 0f, _maxValue);
            _isActive = false;
            _pauseOwners.Clear();
            _inactivityTimer = 0f;
            _elapsedTime = 0f;
            _isDecaying = false;
            _coldZoneTimer = 0f;
            _tepidWarningFired = false;
            _previousZone = GetZoneName();

            Debug.Log($"[FireGaugeManager] Initialized at {_currentValue}/{_maxValue} ({_previousZone} zone)");
        }

        /// <summary>
        /// Starts the fire gauge (begins tracking inactivity and decay).
        /// </summary>
        public void StartFire()
        {
            _isActive = true;
            _pauseOwners.Clear();
            _inactivityTimer = 0f;
            _elapsedTime = 0f;
            _isDecaying = false;
            _coldZoneTimer = 0f;

            PublishFireEvent();
            Debug.Log("[FireGaugeManager] Fire started");
        }

        /// <summary>
        /// Stops the fire gauge permanently (kitchen ended).
        /// </summary>
        public void StopFire()
        {
            _isActive = false;
            Debug.Log("[FireGaugeManager] Fire stopped");
        }

        /// <summary>
        /// Re-arms an extinguished gauge (Dernière Chance rescue). UpdateFire
        /// sets _isActive=false when the value hits 0; without re-arming here,
        /// a rescued kitchen had NO timer for the rest of the stage (the gauge
        /// never drained again and FireExtinguished could never re-fire).
        /// Call after boosting the value back above 0.
        /// </summary>
        public void Reignite()
        {
            if (_currentValue <= 0f)
            {
                Debug.LogWarning("[FireGaugeManager] Reignite called with value at 0 — boost the gauge first.");
                return;
            }

            _isActive = true;
            _inactivityTimer = 0f;
            _isDecaying = false;
            _coldZoneTimer = 0f;

            PublishFireEvent();
            Debug.Log($"[FireGaugeManager] Fire reignited at {_currentValue}");
        }

        /// <summary>
        /// Pauses fire decay on behalf of <paramref name="owner"/>. The gauge
        /// stays paused until every owner has called ResumeFire.
        /// </summary>
        public void PauseFire(string owner = "Legacy")
        {
            _pauseOwners.Add(owner);
            Debug.Log($"[FireGaugeManager] Fire paused by {owner} ({_pauseOwners.Count} owner(s))");
        }

        /// <summary>
        /// Releases <paramref name="owner"/>'s pause on fire decay.
        /// </summary>
        public void ResumeFire(string owner = "Legacy")
        {
            _pauseOwners.Remove(owner);
            Debug.Log($"[FireGaugeManager] Fire resume requested by {owner} ({_pauseOwners.Count} owner(s) left)");
        }

        /// <summary>
        /// Updates the fire gauge each frame. Handles inactivity detection, decay,
        /// zone transitions, and cold zone timeout.
        ///
        /// Sprint 10: Uses progressive decay curve instead of linear acceleration.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last frame.</param>
        public void UpdateFire(float deltaTime)
        {
            if (!_isActive || IsPaused) return;

            _elapsedTime += deltaTime;

            // Track inactivity
            _inactivityTimer += deltaTime;

            if (_inactivityTimer >= GameConstants.FIRE_INACTIVITY_DELAY)
            {
                _isDecaying = true;
            }

            // Apply decay with progressive curve
            if (_isDecaying)
            {
                float progressiveMult = GetProgressiveDecayMultiplier();
                float decayRate = GameConstants.FIRE_DECAY_BASE_RATE * progressiveMult * _decayMultiplier;
                float decayAmount = decayRate * deltaTime;

                _currentValue = Mathf.Max(0f, _currentValue - decayAmount);
            }

            // Early warning when approaching cold zone
            if (!_tepidWarningFired && _currentValue <= TEPID_WARNING_THRESHOLD && _currentValue > 0f)
            {
                _tepidWarningFired = true;
                Debug.Log("[FireGaugeManager] Tepid warning! Fire approaching danger zone.");
                OnTepidWarning?.Invoke();

                GameEvents.Publish(new GameEvents.FireWarningEvent
                {
                    WarningLevel = 1,
                    CurrentValue = _currentValue,
                    SecondsUntilDanger = EstimateSecondsToCold()
                });
            }

            // Check zone transitions
            string currentZone = GetZoneName();
            if (currentZone != _previousZone)
            {
                Debug.Log($"[FireGaugeManager] Zone transition: {_previousZone} -> {currentZone}");

                // Publish zone label event for UI
                PublishZoneLabelEvent(currentZone);

                _previousZone = currentZone;
                OnZoneChanged?.Invoke(currentZone);

                // Reset cold zone timer when leaving cold zone
                if (currentZone != "Cold")
                {
                    _coldZoneTimer = 0f;
                }
            }

            // Cold zone countdown
            if (currentZone == "Cold" && _currentValue > 0f)
            {
                float previousColdTimer = _coldZoneTimer;
                _coldZoneTimer += deltaTime;

                // Fire warning when entering cold zone countdown
                if (previousColdTimer == 0f && _coldZoneTimer > 0f)
                {
                    Debug.Log("[FireGaugeManager] Cold zone warning! 5s until extinguished");
                    OnColdZoneWarning?.Invoke();

                    GameEvents.Publish(new GameEvents.FireWarningEvent
                    {
                        WarningLevel = 2,
                        CurrentValue = _currentValue,
                        SecondsUntilDanger = COLD_ZONE_TIMEOUT
                    });
                }

                if (_coldZoneTimer >= COLD_ZONE_TIMEOUT)
                {
                    _currentValue = 0f;
                }
            }

            // Publish state change
            PublishFireEvent();

            // Check for extinguished
            if (_currentValue <= 0f)
            {
                _isActive = false;
                Debug.Log("[FireGaugeManager] Fire extinguished! Game over.");
                OnFireExtinguished?.Invoke();
            }
        }

        /// <summary>
        /// Boosts fire from a recipe match (3 different ingredients aligned).
        /// </summary>
        public void BoostFromRecipeMatch()
        {
            ApplyBoost(GameConstants.FIRE_BOOST_DISH);
            Debug.Log($"[FireGaugeManager] Recipe match boost +{GameConstants.FIRE_BOOST_DISH}. Fire: {_currentValue}");
        }

        /// <summary>
        /// Boosts fire from a generic filler match.
        /// </summary>
        public void BoostFromFillerMatch()
        {
            ApplyBoost(GameConstants.FIRE_BOOST_FILLER);
            Debug.Log($"[FireGaugeManager] Filler match boost +{GameConstants.FIRE_BOOST_FILLER}. Fire: {_currentValue}");
        }

        /// <summary>
        /// Boosts fire from a Charbon filler match (larger boost).
        /// </summary>
        public void BoostFromCharbonMatch()
        {
            ApplyBoost(GameConstants.FIRE_BOOST_CHARBON);
            Debug.Log($"[FireGaugeManager] Charbon boost +{GameConstants.FIRE_BOOST_CHARBON}. Fire: {_currentValue}");
        }

        /// <summary>
        /// Boosts fire from a cascade chain of sufficient depth.
        /// </summary>
        /// <param name="cascadeDepth">The cascade depth (number of consecutive cascade steps).</param>
        public void BoostFromCascade(int cascadeDepth)
        {
            if (cascadeDepth >= 3)
            {
                ApplyBoost(GameConstants.FIRE_BOOST_CASCADE);
                Debug.Log($"[FireGaugeManager] Cascade boost (depth {cascadeDepth}) +{GameConstants.FIRE_BOOST_CASCADE}. Fire: {_currentValue}");
            }
        }

        /// <summary>
        /// Resets the inactivity timer. Called on any player action (swap attempt).
        /// </summary>
        public void ResetInactivityTimer()
        {
            _inactivityTimer = 0f;
            _isDecaying = false;
        }

        /// <summary>
        /// Applies a generic fire boost. Used by power-ups (Sablier, Derniere Chance).
        /// </summary>
        public void AddBoost(float amount)
        {
            ApplyBoost(amount);
        }

        private void ApplyBoost(float amount)
        {
            _currentValue = Mathf.Min(_currentValue + amount, _maxValue);
            ResetInactivityTimer();

            // Reset cold zone timer on any boost
            _coldZoneTimer = 0f;

            // Reset tepid warning if fire recovers above threshold
            if (_currentValue > TEPID_WARNING_THRESHOLD)
            {
                _tepidWarningFired = false;
            }

            string currentZone = GetZoneName();
            if (currentZone != _previousZone)
            {
                PublishZoneLabelEvent(currentZone);
                _previousZone = currentZone;
                OnZoneChanged?.Invoke(currentZone);
            }

            PublishFireEvent();
        }

        /// <summary>
        /// Estimates how many seconds until fire reaches the cold zone (20).
        /// Used for warning UI display.
        /// </summary>
        private float EstimateSecondsToCold()
        {
            if (_currentValue <= ZONE_COLD_MAX) return 0f;

            float decayRate = GameConstants.FIRE_DECAY_BASE_RATE * GetProgressiveDecayMultiplier() * _decayMultiplier;
            if (decayRate <= 0f) return float.MaxValue;

            return (_currentValue - ZONE_COLD_MAX) / decayRate;
        }

        /// <summary>
        /// Returns the progressive decay multiplier based on elapsed time.
        /// Phase 1 (0-30s): 0.6x (slow start)
        /// Phase 2 (30-60s): 1.0x (normal)
        /// Phase 3 (60s+): 1.5x (accelerated)
        /// </summary>
        private float GetProgressiveDecayMultiplier()
        {
            if (_elapsedTime < DECAY_PHASE_1_END)
                return DECAY_PHASE_1_MULT;
            if (_elapsedTime < DECAY_PHASE_2_END)
                return DECAY_PHASE_2_MULT;
            return DECAY_PHASE_3_MULT;
        }

        private string GetZoneName()
        {
            if (_currentValue <= ZONE_COLD_MAX) return "Cold";
            if (_currentValue <= ZONE_TEPID_MAX) return "Tepid";
            if (_currentValue <= ZONE_OK_MAX) return "Ok";
            if (_currentValue <= ZONE_GOOD_MAX) return "Good";
            return "Hot";
        }

        private float GetScoreMultiplier()
        {
            if (_currentValue <= ZONE_COLD_MAX) return GameConstants.FIRE_MULTIPLIER_COLD;
            if (_currentValue <= ZONE_TEPID_MAX) return GameConstants.FIRE_MULTIPLIER_TEPID;
            if (_currentValue <= ZONE_OK_MAX) return GameConstants.FIRE_MULTIPLIER_OK;
            if (_currentValue <= ZONE_GOOD_MAX) return GameConstants.FIRE_MULTIPLIER_GOOD;
            return GameConstants.FIRE_MULTIPLIER_HOT;
        }

        /// <summary>
        /// Returns the display label for a fire zone.
        /// </summary>
        public static string GetZoneDisplayLabel(string zoneName)
        {
            return zoneName switch
            {
                "Cold" => "DANGER!",
                "Tepid" => "TIEDE...",
                "Ok" => "OK",
                "Good" => "BON!",
                "Hot" => "CHAUD!",
                _ => ""
            };
        }

        private void PublishZoneLabelEvent(string zoneName)
        {
            GameEvents.Publish(new GameEvents.FireZoneLabelEvent
            {
                ZoneName = zoneName,
                DisplayLabel = GetZoneDisplayLabel(zoneName),
                IsDanger = zoneName == "Cold"
            });
        }

        private void PublishFireEvent()
        {
            OnFireChanged?.Invoke(_currentValue, _maxValue, GetZoneName());

            GameEvents.Publish(new GameEvents.FireGaugeChangedEvent
            {
                CurrentValue = _currentValue,
                MaxValue = _maxValue,
                NormalizedValue = NormalizedValue,
                FireZone = GetZoneName(),
                ScoreMultiplier = GetScoreMultiplier()
            });
        }
    }
}
