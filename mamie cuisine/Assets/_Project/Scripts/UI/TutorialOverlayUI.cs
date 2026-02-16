using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays a dark semi-transparent overlay with tutorial messages, a spotlight cutout,
    /// and an animated pointer hand to guide the player through their first levels.
    ///
    /// Subscribes to <see cref="GameEvents.TutorialStepChangedEvent"/> for reactive updates.
    /// Can also be called directly by TutorialManager via public methods.
    ///
    /// The overlay shows:
    ///   - Dark background with configurable alpha
    ///   - Optional spotlight hole positioned over the grid
    ///   - Tutorial message text
    ///   - "Appuie pour continuer" prompt
    ///   - Animated bouncing hand pointer
    /// </summary>
    public class TutorialOverlayUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Overlay Components")]
        [SerializeField] [Tooltip("Dark semi-transparent background overlay")]
        private CanvasGroup _overlayBackground;

        [SerializeField] [Tooltip("Spotlight cutout area positioned over grid")]
        private GameObject _spotlightHole;

        [Header("Text Elements")]
        [SerializeField] [Tooltip("Main tutorial message text")]
        private Text _messageText;

        [SerializeField] [Tooltip("Tap prompt text: 'Appuie pour continuer'")]
        private Text _tapPrompt;

        [Header("Animation")]
        [SerializeField] [Tooltip("Animated hand pointer object")]
        private GameObject _pointerHand;

        [SerializeField] [Tooltip("Bounce amplitude in pixels")]
        private float _pointerBounceAmount = 20f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private bool _showingPointer;
        private Vector3 _pointerOriginalPosition;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Cache original pointer position for animation
            if (_pointerHand != null)
            {
                _pointerOriginalPosition = _pointerHand.transform.localPosition;
                _pointerHand.SetActive(false);
            }

            // Set overlay alpha
            if (_overlayBackground != null)
            {
                _overlayBackground.alpha = GameConstants.TUTORIAL_OVERLAY_ALPHA;
            }

            // Hide overlay on start
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void Update()
        {
            // Animate pointer bounce
            if (_showingPointer && _pointerHand != null && _pointerHand.activeSelf)
            {
                float bounce = Mathf.Sin(Time.time * GameConstants.TUTORIAL_POINTER_ANIM_SPEED * Mathf.PI * 2f) * _pointerBounceAmount;
                Vector3 bouncedPosition = _pointerOriginalPosition;
                bouncedPosition.y += bounce;
                _pointerHand.transform.localPosition = bouncedPosition;
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles tutorial step changes. Shows or hides the overlay based on step index.
        /// StepIndex >= 0: show overlay with message
        /// StepIndex == -1: hide overlay (tutorial ended)
        /// </summary>
        private void OnTutorialStepChanged(GameEvents.TutorialStepChangedEvent evt)
        {
            if (evt.StepIndex >= 0)
            {
                // Show overlay with the provided message
                ShowOverlay(evt.StepMessage, showPointer: true, showSpotlight: true);

                if (_enableDebugLogs)
                {
                    Debug.Log($"[TutorialOverlayUI] Step {evt.StepIndex}: {evt.StepMessage}");
                }
            }
            else
            {
                // Tutorial ended
                HideOverlay();

                if (_enableDebugLogs)
                {
                    Debug.Log("[TutorialOverlayUI] Tutorial ended, overlay hidden.");
                }
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Activates the overlay with the given parameters.
        /// </summary>
        /// <param name="message">Tutorial message text to display.</param>
        /// <param name="showPointer">Whether to show the animated pointer hand.</param>
        /// <param name="showSpotlight">Whether to show the spotlight cutout.</param>
        public void ShowOverlay(string message, bool showPointer, bool showSpotlight)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // Set message text
            if (_messageText != null)
            {
                _messageText.text = message;
            }

            // Show/hide tap prompt
            if (_tapPrompt != null)
            {
                _tapPrompt.gameObject.SetActive(true);
                if (_tapPrompt.text != "Appuie pour continuer")
                {
                    _tapPrompt.text = "Appuie pour continuer";
                }
            }

            // Show/hide pointer
            SetPointerActive(showPointer);

            // Show/hide spotlight
            if (_spotlightHole != null)
            {
                _spotlightHole.SetActive(showSpotlight);
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[TutorialOverlayUI] ShowOverlay: \"{message}\" (pointer={showPointer}, spotlight={showSpotlight})");
            }
        }

        /// <summary>
        /// Deactivates the tutorial overlay.
        /// </summary>
        public void HideOverlay()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            SetPointerActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[TutorialOverlayUI] HideOverlay");
            }
        }

        /// <summary>
        /// Show or hide the animated pointer hand.
        /// </summary>
        /// <param name="active">True to show the pointer, false to hide it.</param>
        public void SetPointerActive(bool active)
        {
            _showingPointer = active;

            if (_pointerHand != null)
            {
                _pointerHand.SetActive(active);

                // Reset pointer to original position when activating
                if (active)
                {
                    _pointerHand.transform.localPosition = _pointerOriginalPosition;
                }
            }
        }

        #endregion
    }
}
