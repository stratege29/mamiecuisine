using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Couche 2 - Hotesse entre niveaux: full-screen Mamie transition screens.
    /// Shows contextual Mamie dialogue before/after market and kitchen stages.
    ///
    /// Screen types:
    /// - PreMarket: "Aujourd'hui on fait du garba !" + dish name
    /// - PreKitchen: Mamie inspects basket, comments on quality (good/average/poor)
    /// - PostKitchen (1 star): moue, "C'est passable..."
    /// - PostKitchen (2 stars): smile, "Pas mal du tout !"
    /// - PostKitchen (3 stars): dance, "Mon petit(e) est devenu(e) chef !"
    /// - Defeat: consolation, "Ca va aller, on recommence"
    ///
    /// Features:
    /// - RPG-style letter-by-letter text scrolling
    /// - Tap to skip typing / advance to next
    /// - Auto-skip after HOSTESS_SCREEN_DURATION seconds
    /// - Skippable at any time by tap
    /// </summary>
    public class MamieHostessUI : MonoBehaviour, IMamieHostess
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _hostessPanel;
        [SerializeField] private Image _mamiePortrait;
        [SerializeField] [Tooltip("Animated face controller (optional, fallback to portrait)")]
        private MamieFaceController _faceController;
        [SerializeField] private Text _mamieNameText;
        [SerializeField] private Text _dialogueText;
        [SerializeField] private Text _contextText;
        [SerializeField] private GameObject _tapToContinueIndicator;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Button _screenButton;

        [Header("Animation States (placeholder sprites)")]
        [SerializeField] [Tooltip("Idle pose sprite")]
        private Sprite _idleSprite;
        [SerializeField] [Tooltip("Talking pose sprite")]
        private Sprite _talkingSprite;
        [SerializeField] [Tooltip("Moue (disappointed) pose sprite")]
        private Sprite _moueSprite;
        [SerializeField] [Tooltip("Smiling pose sprite")]
        private Sprite _smileSprite;
        [SerializeField] [Tooltip("Dancing pose sprite")]
        private Sprite _danceSprite;

        [Header("Live2D")]
        [SerializeField] [Tooltip("Live2D render setup (optional, shows Live2D model via RenderTexture)")]
        private MamieLive2DRenderSetup _live2DRenderSetup;
        [SerializeField] [Tooltip("Live2D controller for emotions/lip-sync")]
        private MamieLive2DController _live2DController;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private SO_DishData _currentDish;
        private Action _onComplete;
        private Coroutine _typingCoroutine;
        private Coroutine _autoSkipCoroutine;
        private bool _isTyping;
        private string _fullText;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }

            if (_screenButton != null)
            {
                _screenButton.onClick.AddListener(OnScreenTapped);
            }
        }

        private void OnDestroy()
        {
            if (_screenButton != null)
            {
                _screenButton.onClick.RemoveListener(OnScreenTapped);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the current dish so dish-specific dialogues take priority over
        /// generic Mamie lines. Pass null to clear.
        /// </summary>
        public void SetCurrentDish(SO_DishData dish)
        {
            _currentDish = dish;
        }

        /// <summary>
        /// Picks a dish-specific line first, falls back to a generic Mamie line,
        /// then to the provided default.
        /// </summary>
        private string PickLine(System.Collections.Generic.List<string> dishLines,
                                System.Collections.Generic.List<string> mamieLines,
                                string fallback)
        {
            string line = SO_DishData.PickRandom(dishLines);
            if (!string.IsNullOrEmpty(line)) return line;
            if (mamieLines != null && mamieLines.Count > 0)
                return mamieLines[UnityEngine.Random.Range(0, mamieLines.Count)];
            return fallback;
        }

        /// <summary>
        /// Shows the pre-market hostess screen.
        /// </summary>
        public void ShowPreMarket(SO_MamieData mamie, string dishName, Action onComplete)
        {
            string dialogue = PickLine(
                _currentDish != null ? _currentDish.preMarketDialogues : null,
                mamie != null ? mamie.preMarketDialogues : null,
                $"Aujourd'hui on fait du {dishName} ! Va me chercher ca au marche !");

            ShowScreen(mamie, dialogue, dishName, _talkingSprite, onComplete);
        }

        /// <summary>
        /// Shows the pre-kitchen hostess screen with basket quality comment.
        /// </summary>
        public void ShowPreKitchen(SO_MamieData mamie, string basketQuality, Action onComplete)
        {
            string fallback = basketQuality switch
            {
                "Good" => "Bon panier ! On va faire un bon plat !",
                "Poor" => "T'as pas beaucoup d'ingredients mais on va se debrouiller...",
                _ => "Voyons voir ce que tu as ramene..."
            };

            string dialogue = PickLine(
                _currentDish != null ? _currentDish.GetBasketDialogues(basketQuality) : null,
                null,
                null);

            if (string.IsNullOrEmpty(dialogue) && mamie != null)
            {
                dialogue = mamie.GetBasketDialogue(basketQuality);
            }
            if (string.IsNullOrEmpty(dialogue))
            {
                dialogue = fallback;
            }

            ShowScreen(mamie, dialogue, $"Panier: {basketQuality}", _talkingSprite, onComplete);
        }

        /// <summary>
        /// Shows the post-kitchen hostess screen based on stars earned.
        /// </summary>
        public void ShowPostKitchen(SO_MamieData mamie, int stars, Action onComplete)
        {
            string dialogue;
            Sprite pose;

            switch (stars)
            {
                case 3:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory3StarDialogues : null,
                        mamie != null ? mamie.victory3StarDialogues : null,
                        "Mon petit(e) est devenu(e) chef !");
                    pose = _danceSprite;
                    break;
                case 2:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory2StarDialogues : null,
                        mamie != null ? mamie.victory2StarDialogues : null,
                        "Pas mal du tout !");
                    pose = _smileSprite;
                    break;
                default:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory1StarDialogues : null,
                        mamie != null ? mamie.victory1StarDialogues : null,
                        "C'est passable...");
                    pose = _moueSprite;
                    break;
            }

            ShowScreen(mamie, dialogue, $"{stars} etoile(s)", pose, onComplete);
        }

        /// <summary>
        /// Shows the defeat hostess screen.
        /// </summary>
        public void ShowDefeat(SO_MamieData mamie, Action onComplete)
        {
            string dialogue = PickLine(
                _currentDish != null ? _currentDish.defeatDialogues : null,
                mamie != null ? mamie.defeatDialogues : null,
                "Ca va aller, on recommence !");

            ShowScreen(mamie, dialogue, "", _moueSprite, onComplete);
        }

        #region SendMessage Wrappers (single parameter for Unity SendMessage)

        /// <summary>
        /// SendMessage wrapper for ShowPreMarket.
        /// args: object[] { SO_MamieData, string dishName, Action onComplete }
        /// </summary>
        public void ShowPreMarketSM(object[] args)
        {
            ShowPreMarket((SO_MamieData)args[0], (string)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowPreKitchen.
        /// args: object[] { SO_MamieData, string basketQuality, Action onComplete }
        /// </summary>
        public void ShowPreKitchenSM(object[] args)
        {
            ShowPreKitchen((SO_MamieData)args[0], (string)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowPostKitchen.
        /// args: object[] { SO_MamieData, int stars, Action onComplete }
        /// </summary>
        public void ShowPostKitchenSM(object[] args)
        {
            ShowPostKitchen((SO_MamieData)args[0], (int)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowDefeat.
        /// args: object[] { SO_MamieData, Action onComplete }
        /// </summary>
        public void ShowDefeatSM(object[] args)
        {
            ShowDefeat((SO_MamieData)args[0], (Action)args[1]);
        }

        #endregion

        /// <summary>
        /// Hides the hostess screen immediately.
        /// </summary>
        public void Hide()
        {
            StopAllScreenCoroutines();

            _live2DRenderSetup?.Hide();
            _faceController?.Hide();

            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }
        }

        #endregion

        #region Private Methods

        private void ShowScreen(SO_MamieData mamie, string dialogue, string context, Sprite pose, Action onComplete)
        {
            if (mamie == null)
            {
                onComplete?.Invoke();
                return;
            }

            _onComplete = onComplete;
            _fullText = dialogue;

            // Priority: Live2D > Face Controller > Static Portrait
            if (_live2DRenderSetup != null)
            {
                // Use Live2D model via RenderTexture
                _live2DRenderSetup.Show();

                // Set emotion on Live2D controller
                if (_live2DController != null)
                {
                    var emotion = MapSpriteToLive2DEmotion(pose);
                    _live2DController.SetEmotion(emotion);
                }

                // Hide other portrait systems
                if (_mamiePortrait != null)
                    _mamiePortrait.gameObject.SetActive(false);
                if (_faceController != null)
                    _faceController.Hide();
            }
            else if (mamie.faceParts != null && _faceController != null)
            {
                // Use animated face controller
                _faceController.Setup(mamie.faceParts);
                _faceController.Show();
                MamieExpression expression = MapSpriteToExpression(pose);
                _faceController.SetExpression(expression);

                // Hide static portrait
                if (_mamiePortrait != null)
                {
                    _mamiePortrait.gameObject.SetActive(false);
                }
            }
            else
            {
                // Use static portrait (existing behavior)
                if (_mamiePortrait != null)
                {
                    _mamiePortrait.sprite = pose != null ? pose : (mamie.portrait != null ? mamie.portrait : _idleSprite);
                    _mamiePortrait.gameObject.SetActive(true);
                }

                // Hide face controller if present
                if (_faceController != null)
                {
                    _faceController.Hide();
                }
            }

            // Set name
            if (_mamieNameText != null)
            {
                _mamieNameText.text = mamie.mamieName;
            }

            // Set context
            if (_contextText != null)
            {
                _contextText.text = context;
                _contextText.gameObject.SetActive(!string.IsNullOrEmpty(context));
            }

            // Clear dialogue text
            if (_dialogueText != null)
            {
                _dialogueText.text = "";
            }

            // Show tap indicator
            if (_tapToContinueIndicator != null)
            {
                _tapToContinueIndicator.SetActive(false);
            }

            // Ensure the parent Canvas component is enabled (MainMenuUI may have disabled it)
            var parentCanvas = GetComponent<Canvas>();
            if (parentCanvas != null)
                parentCanvas.enabled = true;

            // Restore CanvasGroup on the root canvas if it was zeroed by HideGameplayCanvases
            var rootCG = GetComponent<CanvasGroup>();
            if (rootCG != null)
            {
                rootCG.alpha = 1f;
                rootCG.blocksRaycasts = true;
            }

            // Show panel with fade-in
            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(true);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }

            // Start typing and fade-in
            StopAllScreenCoroutines();
            StartCoroutine(FadeIn(0.3f));
            _typingCoroutine = StartCoroutine(TypeText(dialogue));
            _autoSkipCoroutine = StartCoroutine(AutoSkipAfterDelay());

            // Publish subtitle
            GameEvents.Publish(new GameEvents.SubtitleEvent
            {
                Show = true,
                Text = dialogue,
                Duration = GameConstants.HOSTESS_SCREEN_DURATION
            });

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieHostessUI] Showing screen for {mamie.mamieName}: \"{dialogue}\"");
            }
        }

        private void OnScreenTapped()
        {
            Debug.Log($"[MamieHostessUI] Screen tapped. _isTyping={_isTyping}");
            if (_isTyping)
            {
                // Skip typing, show full text
                if (_typingCoroutine != null)
                {
                    StopCoroutine(_typingCoroutine);
                    _typingCoroutine = null;
                }

                _isTyping = false;
                _faceController?.SetTalking(false);
                _live2DController?.SetLipSyncEnabled(false);

                if (_dialogueText != null)
                {
                    _dialogueText.text = _fullText;
                }

                if (_tapToContinueIndicator != null)
                {
                    _tapToContinueIndicator.SetActive(true);
                }
            }
            else
            {
                // Close screen
                CompleteScreen();
            }
        }

        private void CompleteScreen()
        {
            StopAllScreenCoroutines();
            StartCoroutine(FadeOutAndComplete());
        }

        private void StopAllScreenCoroutines()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            if (_autoSkipCoroutine != null)
            {
                StopCoroutine(_autoSkipCoroutine);
                _autoSkipCoroutine = null;
            }
        }

        private IEnumerator FadeIn(float duration)
        {
            if (_canvasGroup == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            _canvasGroup.alpha = 1f;
        }

        private IEnumerator FadeOutAndComplete()
        {
            // Fade out
            if (_canvasGroup != null)
            {
                float elapsed = 0f;
                float duration = 0.2f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    _canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / duration);
                    yield return null;
                }
            }

            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }

            // Hide subtitle
            GameEvents.Publish(new GameEvents.SubtitleEvent { Show = false });

            Debug.Log($"[MamieHostessUI] FadeOut complete. Invoking _onComplete={_onComplete != null}");
            _onComplete?.Invoke();
            _onComplete = null;
        }

        /// <summary>
        /// Types text letter by letter at HOSTESS_TYPING_SPEED.
        /// </summary>
        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _faceController?.SetTalking(true);
            _live2DController?.SetLipSyncEnabled(true);
            float charInterval = 1f / GameConstants.HOSTESS_TYPING_SPEED;

            if (_dialogueText == null)
            {
                _isTyping = false;
                _faceController?.SetTalking(false);
                _live2DController?.SetLipSyncEnabled(false);
                yield break;
            }

            for (int i = 0; i <= text.Length; i++)
            {
                _dialogueText.text = text.Substring(0, i);
                yield return new WaitForSeconds(charInterval);
            }

            _isTyping = false;
            _faceController?.SetTalking(false);
            _live2DController?.SetLipSyncEnabled(false);

            // Show tap indicator
            if (_tapToContinueIndicator != null)
            {
                _tapToContinueIndicator.SetActive(true);
            }
        }

        /// <summary>
        /// Auto-skips the hostess screen after HOSTESS_SCREEN_DURATION seconds.
        /// </summary>
        private IEnumerator AutoSkipAfterDelay()
        {
            yield return new WaitForSeconds(GameConstants.HOSTESS_SCREEN_DURATION);
            CompleteScreen();
        }

        /// <summary>
        /// Maps a pose sprite to a MamieExpression enum for the face controller.
        /// </summary>
        private MamieExpression MapSpriteToExpression(Sprite pose)
        {
            if (pose == _idleSprite)
            {
                return MamieExpression.Neutral;
            }
            else if (pose == _talkingSprite)
            {
                return MamieExpression.Neutral; // Talking is handled by SetTalking, not expression
            }
            else if (pose == _moueSprite)
            {
                return MamieExpression.Moue;
            }
            else if (pose == _smileSprite)
            {
                return MamieExpression.Smile;
            }
            else if (pose == _danceSprite)
            {
                return MamieExpression.Dance;
            }
            else
            {
                return MamieExpression.Neutral;
            }
        }

        /// <summary>
        /// Maps a pose sprite to a Live2D emotion for the Live2D controller.
        /// </summary>
        private MamieLive2DController.Emotion MapSpriteToLive2DEmotion(Sprite pose)
        {
            if (pose == _moueSprite)
                return MamieLive2DController.Emotion.Disappointed;
            if (pose == _smileSprite)
                return MamieLive2DController.Emotion.Happy;
            if (pose == _danceSprite)
                return MamieLive2DController.Emotion.Laughing;
            if (pose == _talkingSprite)
                return MamieLive2DController.Emotion.Neutral;
            return MamieLive2DController.Emotion.Neutral;
        }

        #endregion
    }
}
