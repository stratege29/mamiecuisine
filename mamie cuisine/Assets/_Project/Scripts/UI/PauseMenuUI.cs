using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pause menu overlay shown during gameplay.
    /// Handles resume with countdown, restart, quit, and quick audio settings.
    /// Operates while Time.timeScale = 0.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Overlay")]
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
        [SerializeField] private Text _soundLabel;
        [SerializeField] private Text _musicLabel;

        [Header("Vibrations")]
        [SerializeField] private Toggle _vibrationsToggle;

        [Header("Countdown")]
        [Tooltip("Text display for 3-2-1 countdown")]
        [SerializeField] private Text _countdownText;

        [Header("Confirmation")]
        [Tooltip("Popup for restart/quit confirmations")]
        [SerializeField] private GenericPopupUI _confirmationPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _countdownCoroutine;
        private bool _isCountingDown;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Subscribe to buttons
            if (_resumeButton != null)
            {
                _resumeButton.onClick.AddListener(OnResumeClicked);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(OnRestartClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.AddListener(OnQuitClicked);
            }

            // Subscribe to sliders
            if (_soundSlider != null)
            {
                _soundSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
            }

            if (_musicSlider != null)
            {
                _musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }

            // Subscribe to toggle
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.onValueChanged.AddListener(OnVibrationsToggled);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Awake complete");
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Subscribed to PauseStateChangedEvent");
            }
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Unsubscribed from PauseStateChangedEvent");
            }
        }

        private void OnDestroy()
        {
            // Remove button listeners
            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveListener(OnResumeClicked);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(OnRestartClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.RemoveListener(OnQuitClicked);
            }

            // Remove slider listeners
            if (_soundSlider != null)
            {
                _soundSlider.onValueChanged.RemoveListener(OnSoundVolumeChanged);
            }

            if (_musicSlider != null)
            {
                _musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            }

            // Remove toggle listener
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.onValueChanged.RemoveListener(OnVibrationsToggled);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] OnDestroy complete");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the pause menu overlay.
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            LoadSettings();

            if (_centralPanel != null)
            {
                _centralPanel.gameObject.SetActive(true);
            }

            if (_countdownText != null)
            {
                _countdownText.gameObject.SetActive(false);
            }

            _isCountingDown = false;

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Pause menu shown");
            }
        }

        /// <summary>
        /// Hides the pause menu overlay.
        /// </summary>
        public void Hide()
        {
            // Stop countdown if running
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            _isCountingDown = false;
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Pause menu hidden");
            }
        }

        #endregion

        #region Event Handlers

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            if (evt.IsPaused)
            {
                Show();
            }
            else
            {
                Hide();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PauseMenuUI] Pause state changed: {evt.IsPaused}");
            }
        }

        private void OnResumeClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Resume button clicked");
            }

            if (!_isCountingDown)
            {
                _countdownCoroutine = StartCoroutine(ResumeCountdown());
            }
        }

        private void OnRestartClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Restart button clicked");
            }

            if (_confirmationPopup != null)
            {
                _confirmationPopup.Show(
                    "Recommencer ?",
                    "Tu perdras ta progression.",
                    "Oui",
                    DoRestart,
                    "Non",
                    null
                );
            }
            else
            {
                Debug.LogWarning("[PauseMenuUI] Confirmation popup not assigned");
                DoRestart();
            }
        }

        private void OnQuitClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Quit button clicked");
            }

            if (_confirmationPopup != null)
            {
                _confirmationPopup.Show(
                    "Quitter ?",
                    "Tu perdras ta progression.",
                    "Oui",
                    DoQuit,
                    "Non",
                    null
                );
            }
            else
            {
                Debug.LogWarning("[PauseMenuUI] Confirmation popup not assigned");
                DoQuit();
            }
        }

        private void OnSoundVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("SFXVolume", value);
            PlayerPrefs.Save();

            if (_soundLabel != null)
            {
                _soundLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PauseMenuUI] Sound volume changed: {value}");
            }
        }

        private void OnMusicVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("MusicVolume", value);
            PlayerPrefs.Save();

            if (_musicLabel != null)
            {
                _musicLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PauseMenuUI] Music volume changed: {value}");
            }
        }

        private void OnVibrationsToggled(bool isOn)
        {
            PlayerPrefs.SetInt("Vibrations", isOn ? 1 : 0);
            PlayerPrefs.Save();

            if (_enableDebugLogs)
            {
                Debug.Log($"[PauseMenuUI] Vibrations toggled: {isOn}");
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Loads settings from PlayerPrefs and applies to UI controls.
        /// </summary>
        private void LoadSettings()
        {
            // Load sound volume
            float soundVolume = PlayerPrefs.GetFloat("SFXVolume", GameConstants.DEFAULT_SFX_VOLUME);
            if (_soundSlider != null)
            {
                _soundSlider.value = soundVolume;
            }

            if (_soundLabel != null)
            {
                _soundLabel.text = $"{Mathf.RoundToInt(soundVolume * 100)}%";
            }

            // Load music volume
            float musicVolume = PlayerPrefs.GetFloat("MusicVolume", GameConstants.DEFAULT_MUSIC_VOLUME);
            if (_musicSlider != null)
            {
                _musicSlider.value = musicVolume;
            }

            if (_musicLabel != null)
            {
                _musicLabel.text = $"{Mathf.RoundToInt(musicVolume * 100)}%";
            }

            // Load vibrations
            bool vibrationsEnabled = PlayerPrefs.GetInt("Vibrations", 1) == 1;
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.isOn = vibrationsEnabled;
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PauseMenuUI] Settings loaded - Sound:{soundVolume}, Music:{musicVolume}, Vibrations:{vibrationsEnabled}");
            }
        }

        /// <summary>
        /// Coroutine that displays 3-2-1 countdown before resuming gameplay.
        /// Uses WaitForSecondsRealtime to work with Time.timeScale = 0.
        /// </summary>
        private IEnumerator ResumeCountdown()
        {
            _isCountingDown = true;

            // Hide central panel but keep overlay
            if (_centralPanel != null)
            {
                _centralPanel.gameObject.SetActive(false);
            }

            // Show countdown text
            if (_countdownText != null)
            {
                _countdownText.gameObject.SetActive(true);

                // Display "3"
                _countdownText.text = "3";
                if (_enableDebugLogs)
                {
                    Debug.Log("[PauseMenuUI] Countdown: 3");
                }
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                // Display "2"
                _countdownText.text = "2";
                if (_enableDebugLogs)
                {
                    Debug.Log("[PauseMenuUI] Countdown: 2");
                }
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                // Display "1"
                _countdownText.text = "1";
                if (_enableDebugLogs)
                {
                    Debug.Log("[PauseMenuUI] Countdown: 1");
                }
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL);

                // Hide countdown text
                _countdownText.gameObject.SetActive(false);
            }
            else
            {
                // Fallback if countdown text is not assigned
                Debug.LogWarning("[PauseMenuUI] Countdown text not assigned, using default delay");
                yield return new WaitForSecondsRealtime(GameConstants.PAUSE_COUNTDOWN_INTERVAL * 3);
            }

            _isCountingDown = false;

            // Resume game
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
            else
            {
                Debug.LogError("[PauseMenuUI] GameManager instance not found!");
            }

            // Hide pause menu
            Hide();

            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Countdown complete, game resumed");
            }
        }

        /// <summary>
        /// Restarts the current level by returning to main menu.
        /// Simplified restart that returns to main menu instead of reloading level.
        /// </summary>
        private void DoRestart()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Restarting level");
            }

            // Unpause first
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = false });

            // Return to main menu
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
            else
            {
                Debug.LogError("[PauseMenuUI] GameManager instance not found!");
            }
        }

        /// <summary>
        /// Quits to main menu, abandoning current progress.
        /// </summary>
        private void DoQuit()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PauseMenuUI] Quitting to main menu");
            }

            // Unpause first
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = false });

            // Return to main menu
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
            else
            {
                Debug.LogError("[PauseMenuUI] GameManager instance not found!");
            }
        }

        #endregion
    }
}
