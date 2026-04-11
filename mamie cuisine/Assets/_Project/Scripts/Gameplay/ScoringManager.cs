using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Centralized scoring system for the kitchen phase (Sprint 10).
    /// Calculates final scores with all multipliers:
    ///   - Base dish score (100 pts)
    ///   - Cascade bonus (+50 pts for auto-produced dishes)
    ///   - Fire zone multiplier (0x Cold, 0.5x Tepid, 1x OK, 2x Good, 3x Hot)
    ///   - Maggi multiplier (x2 next dish, consumed once)
    ///   - Piment multiplier (x2 global for 8 seconds)
    ///   - Mamie challenge multiplier (x1.5 during boss stage)
    ///   - Cascade combo bonuses (+200 at x3, +500 at x5+ "DJAKOUADJO!")
    ///   - Filler scores (Charbon 10, Maggi 20, Piment 15, Eau 10, Ustensile 10)
    ///
    /// Publishes ScorePopupEvent for UI feedback on every score change.
    /// </summary>
    public class ScoringManager
    {
        private int _totalScore;
        private bool _isMamieChallenge;

        /// <summary>Current total score.</summary>
        public int TotalScore => _totalScore;

        /// <summary>Fired when score changes. Parameters: (previousScore, newScore, delta).</summary>
        public System.Action<int, int, int> OnScoreChanged;

        public ScoringManager(bool isMamieChallenge = false)
        {
            _totalScore = 0;
            _isMamieChallenge = isMamieChallenge;
        }

        /// <summary>
        /// Scores a recipe match (dish produced).
        /// Applies all multipliers: fire, maggi, piment, mamie, cascade bonus.
        /// </summary>
        /// <param name="fireMultiplier">Current fire zone multiplier.</param>
        /// <param name="maggiMultiplier">Maggi buff multiplier (2.0 if active, 1.0 otherwise).</param>
        /// <param name="pimentMultiplier">Piment timed multiplier (2.0 if active, 1.0 otherwise).</param>
        /// <param name="fromCascade">True if dish was produced by cascade (auto).</param>
        /// <returns>Final points awarded.</returns>
        public int ScoreRecipeMatch(float fireMultiplier, float maggiMultiplier, float pimentMultiplier, bool fromCascade)
        {
            int baseScore = GameConstants.BASE_MATCH_SCORE;
            if (fromCascade) baseScore += GameConstants.CASCADE_DISH_BONUS;

            float mamieMultiplier = _isMamieChallenge ? GameConstants.MAMIE_SCORE_MULTIPLIER : 1f;
            int finalScore = Mathf.RoundToInt(baseScore * fireMultiplier * maggiMultiplier * pimentMultiplier * mamieMultiplier);

            AddScore(finalScore);

            string multiplierText = "";
            if (fireMultiplier > 1f) multiplierText = $"x{fireMultiplier:F0}";
            if (maggiMultiplier > 1f) multiplierText += " Maggi!";
            if (pimentMultiplier > 1f) multiplierText += " Piment!";

            GameEvents.Publish(new GameEvents.ScorePopupEvent
            {
                Points = finalScore,
                MultiplierText = multiplierText.Trim(),
                WorldPosition = Vector3.zero,
                IsRecipeMatch = true
            });

            return finalScore;
        }

        /// <summary>
        /// Scores a filler match with optional Piment multiplier.
        /// </summary>
        /// <param name="effectType">The filler type matched.</param>
        /// <param name="pimentMultiplier">Piment multiplier (2.0 if active, 1.0 otherwise).</param>
        /// <returns>Final points awarded.</returns>
        public int ScoreFillerMatch(FillerEffectType effectType, float pimentMultiplier)
        {
            int baseFillerScore = FillerEffectManager.GetFillerScore(effectType);
            if (baseFillerScore <= 0) return 0;

            float mamieMultiplier = _isMamieChallenge ? GameConstants.MAMIE_SCORE_MULTIPLIER : 1f;
            int finalScore = Mathf.RoundToInt(baseFillerScore * pimentMultiplier * mamieMultiplier);

            AddScore(finalScore);

            if (finalScore > 0)
            {
                GameEvents.Publish(new GameEvents.ScorePopupEvent
                {
                    Points = finalScore,
                    MultiplierText = pimentMultiplier > 1f ? "Piment!" : "",
                    WorldPosition = Vector3.zero,
                    IsRecipeMatch = false
                });
            }

            return finalScore;
        }

        /// <summary>
        /// Awards cascade combo bonus based on cascade depth.
        /// +200 at depth 3, +500 at depth 5+ (DJAKOUADJO!).
        /// </summary>
        /// <param name="cascadeDepth">Current cascade depth.</param>
        /// <returns>Bonus points awarded (0 if depth too low).</returns>
        public int ScoreCascadeCombo(int cascadeDepth)
        {
            int bonus = 0;
            bool isMega = false;

            if (cascadeDepth >= GameConstants.MEGA_COMBO_THRESHOLD)
            {
                bonus = GameConstants.COMBO_BONUS_5;
                isMega = true;
            }
            else if (cascadeDepth >= 3)
            {
                bonus = GameConstants.COMBO_BONUS_3;
            }

            if (bonus > 0)
            {
                float mamieMultiplier = _isMamieChallenge ? GameConstants.MAMIE_SCORE_MULTIPLIER : 1f;
                bonus = Mathf.RoundToInt(bonus * mamieMultiplier);
                AddScore(bonus);
            }

            // Publish combo events starting at x2 so the on-screen multiplier
            // display shows up even when no score bonus is awarded yet.
            if (cascadeDepth >= 2)
            {
                GameEvents.Publish(new GameEvents.CascadeComboEvent
                {
                    CascadeDepth = cascadeDepth,
                    BonusPoints = bonus,
                    IsMegaCombo = isMega
                });

                GameEvents.Publish(new GameEvents.ComboEvent
                {
                    ComboCount = cascadeDepth,
                    BonusPoints = bonus,
                    IsMegaCombo = isMega
                });

                Debug.Log($"[ScoringManager] Cascade combo x{cascadeDepth}: +{bonus} pts" +
                          (isMega ? " DJAKOUADJO!" : ""));
            }

            return bonus;
        }

        /// <summary>
        /// Resets the score to 0.
        /// </summary>
        public void Reset()
        {
            _totalScore = 0;
        }

        private void AddScore(int points)
        {
            int previous = _totalScore;
            _totalScore += points;
            OnScoreChanged?.Invoke(previous, _totalScore, points);

            GameEvents.Publish(new GameEvents.ScoreChangedEvent
            {
                PreviousScore = previous,
                NewScore = _totalScore,
                Delta = points
            });
        }
    }
}
