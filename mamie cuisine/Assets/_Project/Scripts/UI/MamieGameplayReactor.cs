using UnityEngine;
using System.Collections;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Small reactive Mamie face displayed during kitchen gameplay.
    /// Subscribes to game events and triggers facial expressions on MamieFaceController.
    /// Expressions have a priority system: higher-priority reactions override lower ones.
    /// When no reaction is active, face returns to base expression (Neutral or Moue if fire is low).
    /// </summary>
    public class MamieGameplayReactor : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Components")]
        [SerializeField] private MamieFaceController _faceController;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _reactionCoroutine;
        private Coroutine _fadeCoroutine;
        private MamieExpression _baseExpression = MamieExpression.Neutral;
        private MamieExpression _currentReaction = MamieExpression.Neutral;
        private bool _isFireLow;

        // Cached WaitForSeconds to avoid GC allocations
        private static readonly WaitForSeconds WaitReactionDefault = new WaitForSeconds(GameConstants.REACTION_DURATION);
        private static readonly WaitForSeconds WaitOneSecond = new WaitForSeconds(1f);
        private static readonly WaitForSeconds WaitTwoSeconds = new WaitForSeconds(2f);
        private static readonly WaitForSeconds WaitThreeSeconds = new WaitForSeconds(3f);
        private static readonly WaitForSeconds WaitFadeStep = new WaitForSeconds(0.016f); // ~60fps fade

        // Fire threshold with hysteresis to prevent flickering
        private const float FIRE_LOW_ENTER = 0.25f;
        private const float FIRE_LOW_EXIT = 0.35f;
        private const float FADE_DURATION = 0.3f;

        #endregion

        #region Public API

        /// <summary>
        /// Initialize the face controller with face parts and fade in.
        /// Called by LevelFlowManager or KitchenGameManager when kitchen phase starts.
        /// </summary>
        public void Setup(SO_MamieFaceParts faceParts)
        {
            _faceController.Setup(faceParts);
            _faceController.SetExpression(MamieExpression.Neutral);
            _baseExpression = MamieExpression.Neutral;
            _isFireLow = false;
            _currentReaction = MamieExpression.Neutral;
            FadeIn();
        }

        /// <summary>
        /// Fade out and clean up. Called when kitchen phase ends.
        /// </summary>
        public void Teardown()
        {
            StopReaction();
            FadeOut();
        }

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            StopReaction();
            StopFade();
        }

        #endregion

        #region Event Subscription

        private void SubscribeEvents()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.ComboEvent>(OnCombo);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void UnsubscribeEvents()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.ComboEvent>(OnCombo);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        #endregion

        #region Event Handlers

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            // Only react to recipe matches - non-recipe matches are too frequent
            if (!evt.IsRecipeMatch) return;

            TriggerReaction(MamieExpression.Smile, WaitReactionDefault);
            LogDebug("MatchDetected (recipe) -> Smile");
        }

        private void OnCombo(GameEvents.ComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // DJAKOUADJO! mega combo -> extended dance
                TriggerReaction(MamieExpression.Dance, WaitThreeSeconds);
                LogDebug("ComboEvent (MegaCombo) -> Dance 3s");
            }
            else if (evt.ComboCount >= 3)
            {
                // Good combo -> surprise then dance
                TriggerComboSequence();
                LogDebug("ComboEvent (combo >= 3) -> Surprise 1s then Dance 1.5s");
            }
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (!evt.IsMegaCombo) return;

            TriggerReaction(MamieExpression.Dance, WaitThreeSeconds);
            LogDebug("CascadeComboEvent (MegaCombo) -> Dance 3s");
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            if (!_isFireLow && evt.NormalizedValue < FIRE_LOW_ENTER)
            {
                // Fire dropped below threshold
                _isFireLow = true;
                _baseExpression = MamieExpression.Moue;

                // If no higher-priority reaction is playing, show Moue immediately
                if (GetPriority(_currentReaction) <= GetPriority(MamieExpression.Moue))
                {
                    _faceController.SetExpression(MamieExpression.Moue);
                    _currentReaction = MamieExpression.Moue;
                }
                LogDebug("FireGauge low -> base = Moue");
            }
            else if (_isFireLow && evt.NormalizedValue > FIRE_LOW_EXIT)
            {
                // Fire recovered above hysteresis threshold
                _isFireLow = false;
                _baseExpression = MamieExpression.Neutral;

                // If currently showing Moue from fire-low state, return to Neutral
                if (_currentReaction == MamieExpression.Moue && _reactionCoroutine == null)
                {
                    _faceController.SetExpression(MamieExpression.Neutral);
                    _currentReaction = MamieExpression.Neutral;
                }
                LogDebug("FireGauge recovered -> base = Neutral");
            }
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            TriggerReaction(MamieExpression.Smile, WaitTwoSeconds);
            LogDebug("DishProduced -> Smile 2s");
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            // All voice comments trigger Talking expression (Mamie is speaking)
            // then fall back to a contextual expression
            if (evt.TriggerType == "Inactivite")
            {
                TriggerReaction(MamieExpression.Surprise, WaitTwoSeconds);
                LogDebug("VoiceComment (Inactivite) -> Surprise 2s");
            }
            else if (evt.TriggerType == "FeuBaisse")
            {
                TriggerReaction(MamieExpression.Anger, WaitTwoSeconds);
                LogDebug("VoiceComment (FeuBaisse) -> Anger 2s");
            }
            else if (evt.TriggerType == "CoupsBas")
            {
                TriggerReaction(MamieExpression.Moue, WaitTwoSeconds);
                LogDebug("VoiceComment (CoupsBas) -> Moue 2s");
            }
            else if (evt.TriggerType == "Echec")
            {
                TriggerReaction(MamieExpression.Moue, WaitTwoSeconds);
                LogDebug("VoiceComment (Echec) -> Moue 2s");
            }
            else
            {
                // BonCoup, Combo, BonAchat, PanierMiPlein, CaisseDetruite,
                // ComboMarket, PlatProduit — all positive → Talking then Smile
                TriggerReaction(MamieExpression.Talking, WaitTwoSeconds);
                LogDebug($"VoiceComment ({evt.TriggerType}) -> Talking 2s");
            }
        }

        #endregion

        #region Reaction System

        /// <summary>
        /// Returns priority for the given expression. Higher value = higher priority.
        /// Dance > Surprise > Anger > Moue > Smile > Neutral
        /// </summary>
        private static int GetPriority(MamieExpression expr)
        {
            switch (expr)
            {
                case MamieExpression.Dance:    return 5;
                case MamieExpression.Surprise: return 4;
                case MamieExpression.Anger:    return 3;
                case MamieExpression.Moue:     return 2;
                case MamieExpression.Talking:  return 1;
                case MamieExpression.Smile:    return 1;
                case MamieExpression.Neutral:  return 0;
                default:                       return 0;
            }
        }

        /// <summary>
        /// Triggers a timed reaction. Only overrides the current reaction if the new
        /// expression has equal or higher priority. After the duration, returns to
        /// base expression (Neutral or Moue if fire is low).
        /// </summary>
        private void TriggerReaction(MamieExpression expression, WaitForSeconds duration)
        {
            // Only override if new reaction is at least as important
            if (_reactionCoroutine != null && GetPriority(expression) < GetPriority(_currentReaction))
                return;

            StopReaction();
            _reactionCoroutine = StartCoroutine(ReactionCoroutine(expression, duration));
        }

        private IEnumerator ReactionCoroutine(MamieExpression expression, WaitForSeconds duration)
        {
            _currentReaction = expression;
            _faceController.SetExpression(expression);

            yield return duration;

            ReturnToBase();
            _reactionCoroutine = null;
        }

        /// <summary>
        /// Combo sequence: Surprise for 1s, then Dance for 1.5s.
        /// This is a special two-phase reaction that bypasses the normal single-trigger system.
        /// </summary>
        private void TriggerComboSequence()
        {
            // Only override if Surprise priority is high enough
            if (_reactionCoroutine != null && GetPriority(MamieExpression.Surprise) < GetPriority(_currentReaction))
                return;

            StopReaction();
            _reactionCoroutine = StartCoroutine(ComboSequenceCoroutine());
        }

        private IEnumerator ComboSequenceCoroutine()
        {
            // Phase 1: Surprise
            _currentReaction = MamieExpression.Surprise;
            _faceController.SetExpression(MamieExpression.Surprise);
            yield return WaitOneSecond;

            // Phase 2: Dance
            _currentReaction = MamieExpression.Dance;
            _faceController.SetExpression(MamieExpression.Dance);
            yield return WaitReactionDefault;

            ReturnToBase();
            _reactionCoroutine = null;
        }

        /// <summary>
        /// Returns face to the current base expression (Neutral or Moue if fire is low).
        /// </summary>
        private void ReturnToBase()
        {
            _currentReaction = _baseExpression;
            _faceController.SetExpression(_baseExpression);
        }

        private void StopReaction()
        {
            if (_reactionCoroutine != null)
            {
                StopCoroutine(_reactionCoroutine);
                _reactionCoroutine = null;
            }
        }

        #endregion

        #region Fade In/Out

        private void FadeIn()
        {
            StopFade();
            _faceController.Show();
            _fadeCoroutine = StartCoroutine(FadeCoroutine(0f, 1f));
        }

        private void FadeOut()
        {
            StopFade();
            _fadeCoroutine = StartCoroutine(FadeOutCoroutine());
        }

        private IEnumerator FadeCoroutine(float from, float to)
        {
            if (_canvasGroup == null) yield break;

            float elapsed = 0f;
            _canvasGroup.alpha = from;

            while (elapsed < FADE_DURATION)
            {
                elapsed += Time.deltaTime;
                // Lerp alpha linearly over FADE_DURATION
                float t = elapsed / FADE_DURATION;
                if (t > 1f) t = 1f;
                _canvasGroup.alpha = from + (to - from) * t;
                yield return null;
            }

            _canvasGroup.alpha = to;
            _fadeCoroutine = null;
        }

        private IEnumerator FadeOutCoroutine()
        {
            yield return FadeCoroutine(1f, 0f);
            _faceController.Hide();
            _fadeCoroutine = null;
        }

        private void StopFade()
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
                Debug.Log("[MamieGameplayReactor] " + message);
        }

        #endregion
    }
}
