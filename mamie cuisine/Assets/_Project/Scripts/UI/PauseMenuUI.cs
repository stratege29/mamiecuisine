using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pause menu overlay shown during gameplay.
    /// Handles resume with countdown, restart, quit, and quick audio settings.
    /// Operates while Time.timeScale = 0.
    ///
    /// Visibility is controlled via CanvasGroup (not SetActive) so that OnEnable
    /// fires at scene start and event subscriptions stay alive.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Overlay")]
        [Tooltip("CanvasGroup on this GameObject — controls visibility")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [Tooltip("Semi-transparent dark background overlay")]
        [SerializeField] private Image _darkOverlay;
        [Tooltip("Central panel with buttons and controls")]
        [SerializeField] private RectTransform _centralPanel;

        [Header("Buttons")]
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;

        [Header("Audio Controls")]
        [SerializeField] private Slider _soundSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _voiceSlider;
        [SerializeField] private TextMeshProUGUI _soundLabel;
        [SerializeField] private TextMeshProUGUI _musicLabel;
        [SerializeField] private TextMeshProUGUI _voiceLabel;

        [Header("Vibrations")]
        [SerializeField] private Toggle _vibrationsToggle;

        [Header("Countdown")]
        [Tooltip("Text display for 3-2-1 countdown")]
        [SerializeField] private TextMeshProUGUI _countdownText;

        [Header("Confirmation")]
        [Tooltip("Popup for restart/quit confirmations")]
        [SerializeField] private GenericPopupUI _confirmationPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _countdownCoroutine;
        private bool _isCountingDown;
        private Tween _panelTween;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Auto-add CanvasGroup if not assigned
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Subscribe to buttons
            if (_resumeButton != null)
                _resumeButton.onClick.AddListener(OnResumeClicked);

            if (_restartButton != null)
                _restartButton.onClick.AddListener(OnRestartClicked);

            if (_quitButton != null)
                _quitButton.onClick.AddListener(OnQuitClicked);

            // Subscribe to sliders
            if (_soundSlider != null)
                _soundSlider.onValueChanged.AddListener(OnSoundVolumeChanged);

            if (_musicSlider != null)
                _musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

            if (_voiceSlider != null)
                _voiceSlider.onValueChanged.AddListener(OnVoiceVolumeChanged);

            // Subscribe to toggle
            if (_vibrationsToggle != null)
                _vibrationsToggle.onValueChanged.AddListener(OnVibrationsToggled);

            // Start hidden (via CanvasGroup, GO stays active)
            SetVisible(false);

            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Awake complete");
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);

            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Subscribed to PauseStateChangedEvent");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);

            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Unsubscribed from PauseStateChangedEvent");
        }

        private void OnDestroy()
        {
            _panelTween?.Kill();

            if (_resumeButton != null)
                _resumeButton.onClick.RemoveListener(OnResumeClicked);
            if (_restartButton != null)
                _restartButton.onClick.RemoveListener(OnRestartClicked);
            if (_quitButton != null)
                _quitButton.onClick.RemoveListener(OnQuitClicked);
            if (_soundSlider != null)
                _soundSlider.onValueChanged.RemoveListener(OnSoundVolumeChanged);
            if (_musicSlider != null)
                _musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            if (_voiceSlider != null)
                _voiceSlider.onValueChanged.RemoveListener(OnVoiceVolumeChanged);
            if (_vibrationsToggle != null)
                _vibrationsToggle.onValueChanged.RemoveListener(OnVibrationsToggled);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the pause menu overlay with scale animation.
        /// </summary>
        public void Show()
        {
            SetVisible(true);
            LoadSettings();

            if (_centralPanel != null)
            {
                _centralPanel.gameObject.SetActive(true);
                _panelTween?.Kill();
                _centralPanel.localScale = Vector3.zero;
                _panelTween = _centralPanel.DOScale(1f, 0.25f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true);
            }

            if (_countdownText != null)
                _countdownText.gameObject.SetActive(false);

            // Actually STOP any in-flight resume countdown — clearing only the
            // flag let the old coroutine run to completion and call
            // ResumeGame(), un-pausing the game underneath the freshly shown
            // pause menu.
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }
            _isCountingDown = false;

            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Pause menu shown");
        }

        /// <summary>
        /// Hides the pause menu overlay.
        /// </summary>
        public void Hide()
        {
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            _isCountingDown = false;
            _panelTween?.Kill();
            SetVisible(false);

            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Pause menu hidden");
        }

        #endregion

        #region Event Handlers

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            if (evt.IsPaused)
                Show();
            else
                Hide();

            if (_enableDebugLogs)
                Debug.Log($"[PauseMenuUI] Pause state changed: {evt.IsPaused}");
        }

        private void OnResumeClicked()
        {
            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Resume button clicked");

            if (!_isCountingDown)
                _countdownCoroutine = StartCoroutine(ResumeCountdown());
        }

        private void OnRestartClicked()
        {
            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Restart button clicked");

            if (_confirmationPopup != null)
            {
                _confirmationPopup.Show(
                    "Recommencer ?",
                    "Tu perdras ta progression.",
                    "Oui", DoRestart,
                    "Non", null
                );
            }
            else
            {
                DoRestart();
            }
        }

        private void OnQuitClicked()
        {
            if (_enableDebugLogs)
                Debug.Log("[PauseMenuUI] Quit button clicked");

            if (_confirmationPopup != null)
            {
                _confirmationPopup.Show(
                    "Quitter ?",
                    "Tu perdras ta progression.",
                    "Oui", DoQuit,
                    "Non", null
                );
            }
            else
            {
                DoQuit();
            }
        }

        private void OnSoundVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("SFXVolume", value);
            PlayerPrefs.Save();

            GameEvents.Publish(new GameEvents.AudioVolumeChangedEvent
            {
                Category = "SFX",
                Volume = value
            });

            if (_soundLabel != null)
                _soundLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        private void OnMusicVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("MusicVolume", value);
            PlayerPrefs.Save();

            GameEvents.Publish(new GameEvents.AudioVolumeChangedEvent
            {
                Category = "Music",
                Volume = value
            });

            if (_musicLabel != null)
                _musicLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        private void OnVoiceVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("VoiceVolume", value);
            PlayerPrefs.Save();

            GameEvents.Publish(new GameEvents.AudioVolumeChangedEvent
            {
                Category = "Voice",
                Volume = value
            });

            if (_voiceLabel != null)
                _voiceLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
        }

        private void OnVibrationsToggled(bool isOn)
        {
            PlayerPrefs.SetInt("Vibrations", isOn ? 1 : 0);
            PlayerPrefs.Save();
            HapticsManager.HapticsEnabled = isOn;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Controls visibility via CanvasGroup. GameObject stays active.
        /// </summary>
        private void SetVisible(bool visible)
        {
            if (_canvasGroup == null) return;
            _canvasGroup.alpha = visible ? 1f : 0f;
            _canvasGroup.interactable = visible;
            _canvasGroup.blocksRaycasts = visible;
        }

        private void LoadSettings()
        {
            float soundVolume = PlayerPrefs.GetFloat("SFXVolume", GameConstants.DEFAULT_SFX_VOLUME);
            if (_soundSlider != null)
                _soundSlider.value = soundVolume;
            if (_soundLabel != null)
                _soundLabel.text = $"{Mathf.RoundToInt(soundVolume * 100)}%";

            float musicVolume = PlayerPrefs.GetFloat("MusicVolume", GameConstants.DEFAULT_MUSIC_VOLUME);
            if (_musicSlider != null)
                _musicSlider.value = musicVolume;
            if (_musicLabel != null)
                _musicLabel.text = $"{Mathf.RoundToInt(musicVolume * 100)}%";

            float voiceVolume = PlayerPrefs.GetFloat("VoiceVolume", GameConstants.DEFAULT_VOICE_VOLUME);
            if (_voiceSlider != null)
                _voiceSlider.value = voiceVolume;
            if (_voiceLabel != null)
                _voiceLabel.text = $"{Mathf.RoundToInt(voiceVolume * 100)}%";

            bool vibrationsEnabled = PlayerPrefs.GetInt("Vibrations", 1) == 1;
            if (_vibrationsToggle != null)
                _vibrationsToggle.isOn = vibrationsEnabled;
        }

        private IEnumerator ResumeCountdown()
        {
            _isCountingDown = true;

            // Animate panel out then hide
            if (_centralPanel != null)
            {
                _panelTween?.Kill();
                _panelTween = _centralPanel.DOScale(0f, 0.15f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
                yield return new WaitForSecondsRealtime(0.15f);
                _centralPanel.gameObject.SetActive(false);
            }

            // Show countdown text
            if (_countdownText != null)
            {
                _countdownText.gameObject.SetActive(true);

                _countdownText.text = "3";
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                _countdownText.text = "2";
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                _countdownText.text = "1";
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                _countdownText.gameObject.SetActive(false);
            }
            else
            {
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL * 3);
            }

            _isCountingDown = false;

            // Resume game
            if (GameManager.Instance != null)
                GameManager.Instance.ResumeGame();

            Hide();
        }

        private void DoRestart()
        {
            Hide();

            // Unpause first, then request retry via event (LevelFlowManager handles it)
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
                GameManager.Instance.ResumeGame();

            GameEvents.Publish(new GameEvents.LevelRetryRequestedEvent());
        }

        private void DoQuit()
        {
            Hide();

            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.IsPaused)
                    GameManager.Instance.ResumeGame();

                // Notify LevelFlowManager to tear down active sections + subscriptions
                // BEFORE returning to the map. Otherwise stale subscriptions on
                // market/kitchen managers leak into the next level attempt.
                GameEvents.Publish(new GameEvents.LevelQuitRequestedEvent());

                GameManager.Instance.ReturnToMap();
            }
        }

        #endregion
    }
}
