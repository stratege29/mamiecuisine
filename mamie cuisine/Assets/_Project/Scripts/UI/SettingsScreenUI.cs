using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using MamieCuisine.Core;
using MamieCuisine.Economy;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Settings screen for audio, vibrations, language, account linking, and info.
    /// Persists all settings to PlayerPrefs.
    /// </summary>
    public class SettingsScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Audio")]
        [SerializeField] private Slider _musicVolumeSlider;
        [SerializeField] private TextMeshProUGUI _musicVolumeLabel;
        [SerializeField] private Slider _sfxVolumeSlider;
        [SerializeField] private TextMeshProUGUI _sfxVolumeLabel;
        [SerializeField] private Slider _voiceVolumeSlider;
        [SerializeField] private TextMeshProUGUI _voiceVolumeLabel;

        [Header("Vibrations")]
        [SerializeField] private Toggle _vibrationsToggle;

        [Header("Language")]
        [SerializeField] private Button _frenchButton;
        [SerializeField] private Button _englishButton;
        [SerializeField] private Image _frenchHighlight;
        [SerializeField] private Image _englishHighlight;

        [Header("Account")]
        [SerializeField] private Button _linkFacebookButton;
        [SerializeField] private Button _linkGoogleButton;
        [SerializeField] private Button _linkAppleButton;
        [SerializeField] private TextMeshProUGUI _accountStatusText;

        [Header("Subtitles (Sprint 12)")]
        [SerializeField] private Toggle _subtitlesToggle;
        [SerializeField] private Button _subtitleSizeSmallButton;
        [SerializeField] private Button _subtitleSizeMediumButton;
        [SerializeField] private Button _subtitleSizeLargeButton;
        [SerializeField] private SubtitleUI _subtitleUI;

        [Header("Notifications")]
        [SerializeField] private Toggle _notificationsToggle;

        [Header("Reset Progress")]
        [SerializeField] private Button _resetProgressButton;

        [Header("Info")]
        [SerializeField] private Button _creditsButton;
        [SerializeField] private TextMeshProUGUI _versionText;
        [SerializeField] private GenericPopupUI _genericPopup;

        [Header("Navigation")]
        [SerializeField] private Button _backButton;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private string _currentLanguage;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Subscribe to audio sliders
            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }

            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
            }

            if (_voiceVolumeSlider != null)
            {
                _voiceVolumeSlider.onValueChanged.AddListener(OnVoiceVolumeChanged);
            }

            // Subscribe to toggles
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.onValueChanged.AddListener(OnVibrationsToggled);
            }

            if (_notificationsToggle != null)
            {
                _notificationsToggle.onValueChanged.AddListener(OnNotificationsToggled);
            }

            // Subscribe to subtitles toggle
            if (_subtitlesToggle != null)
            {
                _subtitlesToggle.onValueChanged.AddListener(OnSubtitlesToggled);
            }

            if (_subtitleSizeSmallButton != null)
            {
                _subtitleSizeSmallButton.onClick.AddListener(() => OnSubtitleSizeChanged(0));
            }

            if (_subtitleSizeMediumButton != null)
            {
                _subtitleSizeMediumButton.onClick.AddListener(() => OnSubtitleSizeChanged(1));
            }

            if (_subtitleSizeLargeButton != null)
            {
                _subtitleSizeLargeButton.onClick.AddListener(() => OnSubtitleSizeChanged(2));
            }

            // Subscribe to language buttons
            if (_frenchButton != null)
            {
                _frenchButton.onClick.AddListener(OnFrenchSelected);
            }

            if (_englishButton != null)
            {
                _englishButton.onClick.AddListener(OnEnglishSelected);
            }

            // Subscribe to account buttons
            if (_linkFacebookButton != null)
            {
                _linkFacebookButton.onClick.AddListener(OnLinkFacebook);
            }

            if (_linkGoogleButton != null)
            {
                _linkGoogleButton.onClick.AddListener(OnLinkGoogle);
            }

            if (_linkAppleButton != null)
            {
                _linkAppleButton.onClick.AddListener(OnLinkApple);
            }

            // Subscribe to reset progress button
            if (_resetProgressButton != null)
            {
                _resetProgressButton.onClick.AddListener(OnResetProgressClicked);
            }

            // Subscribe to info buttons
            if (_creditsButton != null)
            {
                _creditsButton.onClick.AddListener(OnCreditsClicked);
            }

            // Subscribe to navigation
            if (_backButton != null)
            {
                _backButton.onClick.AddListener(OnBackClicked);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Awake complete");
            }
        }

        private void Start()
        {
            LoadSettings();
            UpdateVersionDisplay();

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Settings loaded and applied");
            }
        }

        private void OnDestroy()
        {
            // Remove slider listeners
            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            }

            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.onValueChanged.RemoveListener(OnSFXVolumeChanged);
            }

            if (_voiceVolumeSlider != null)
            {
                _voiceVolumeSlider.onValueChanged.RemoveListener(OnVoiceVolumeChanged);
            }

            // Remove toggle listeners
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.onValueChanged.RemoveListener(OnVibrationsToggled);
            }

            if (_notificationsToggle != null)
            {
                _notificationsToggle.onValueChanged.RemoveListener(OnNotificationsToggled);
            }

            // Remove subtitle listeners
            if (_subtitlesToggle != null)
            {
                _subtitlesToggle.onValueChanged.RemoveListener(OnSubtitlesToggled);
            }

            // Remove language button listeners
            if (_frenchButton != null)
            {
                _frenchButton.onClick.RemoveListener(OnFrenchSelected);
            }

            if (_englishButton != null)
            {
                _englishButton.onClick.RemoveListener(OnEnglishSelected);
            }

            // Remove account button listeners
            if (_linkFacebookButton != null)
            {
                _linkFacebookButton.onClick.RemoveListener(OnLinkFacebook);
            }

            if (_linkGoogleButton != null)
            {
                _linkGoogleButton.onClick.RemoveListener(OnLinkGoogle);
            }

            if (_linkAppleButton != null)
            {
                _linkAppleButton.onClick.RemoveListener(OnLinkApple);
            }

            // Remove reset progress listener
            if (_resetProgressButton != null)
            {
                _resetProgressButton.onClick.RemoveListener(OnResetProgressClicked);
            }

            // Remove info button listeners
            if (_creditsButton != null)
            {
                _creditsButton.onClick.RemoveListener(OnCreditsClicked);
            }

            // Remove navigation listeners
            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(OnBackClicked);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] OnDestroy complete");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the settings screen.
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            EnsureBackground();

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Settings screen shown");
            }
        }

        /// <summary>
        /// Hides the settings screen.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Settings screen hidden");
            }
        }

        /// <summary>
        /// Ensures the settings screen has an opaque background.
        /// </summary>
        private void EnsureBackground()
        {
            Transform parent = transform.Find("SafeArea") ?? transform;
            if (parent.Find("SettingsBackground") != null) return;

            var bgGO = new GameObject("SettingsBackground");
            bgGO.transform.SetParent(parent, false);
            bgGO.transform.SetAsFirstSibling();

            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var bgImage = bgGO.AddComponent<Image>();
            bgImage.color = new Color(0.92f, 0.87f, 0.76f, 1f); // Warm beige
            bgImage.raycastTarget = true; // Block clicks through to map
        }

        #endregion

        #region Event Handlers

        private void OnMusicVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("MusicVolume", value);
            PlayerPrefs.Save();

            GameEvents.Publish(new GameEvents.AudioVolumeChangedEvent
            {
                Category = "Music",
                Volume = value
            });

            if (_musicVolumeLabel != null)
            {
                _musicVolumeLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Music volume changed: {value}");
            }
        }

        private void OnSFXVolumeChanged(float value)
        {
            PlayerPrefs.SetFloat("SFXVolume", value);
            PlayerPrefs.Save();

            GameEvents.Publish(new GameEvents.AudioVolumeChangedEvent
            {
                Category = "SFX",
                Volume = value
            });

            if (_sfxVolumeLabel != null)
            {
                _sfxVolumeLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] SFX volume changed: {value}");
            }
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

            if (_voiceVolumeLabel != null)
            {
                _voiceVolumeLabel.text = $"{Mathf.RoundToInt(value * 100)}%";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Voice volume changed: {value}");
            }
        }

        private void OnVibrationsToggled(bool isOn)
        {
            PlayerPrefs.SetInt("Vibrations", isOn ? 1 : 0);
            PlayerPrefs.Save();

            HapticsManager.HapticsEnabled = isOn;

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Vibrations toggled: {isOn}");
            }
        }

        private void OnNotificationsToggled(bool isOn)
        {
            PlayerPrefs.SetInt("Notifications", isOn ? 1 : 0);
            PlayerPrefs.Save();

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Notifications toggled: {isOn}");
            }
        }

        private void OnSubtitlesToggled(bool isOn)
        {
            if (_subtitleUI != null)
            {
                _subtitleUI.SetEnabled(isOn);
            }
            else
            {
                PlayerPrefs.SetInt("SubtitlesEnabled", isOn ? 1 : 0);
                PlayerPrefs.Save();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Subtitles toggled: {isOn}");
            }
        }

        private void OnSubtitleSizeChanged(int sizeIndex)
        {
            if (_subtitleUI != null)
            {
                _subtitleUI.SetSize(sizeIndex);
            }
            else
            {
                PlayerPrefs.SetInt("SubtitleSize", sizeIndex);
                PlayerPrefs.Save();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Subtitle size changed: {sizeIndex}");
            }
        }

        private void OnFrenchSelected()
        {
            _currentLanguage = "FR";
            PlayerPrefs.SetString("Language", _currentLanguage);
            PlayerPrefs.Save();

            UpdateLanguageHighlight();

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] French language selected");
            }
        }

        private void OnEnglishSelected()
        {
            _currentLanguage = "EN";
            PlayerPrefs.SetString("Language", _currentLanguage);
            PlayerPrefs.Save();

            UpdateLanguageHighlight();

            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] English language selected");
            }
        }

        private void OnLinkFacebook()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Link Facebook clicked - feature not yet implemented");
            }

            // TODO: Implement Facebook account linking
        }

        private void OnLinkGoogle()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Link Google clicked - feature not yet implemented");
            }

            // TODO: Implement Google account linking
        }

        private void OnLinkApple()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Link Apple clicked - feature not yet implemented");
            }

            // TODO: Implement Apple account linking
        }

        private void OnCreditsClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Credits clicked");
            }

            if (_genericPopup != null)
            {
                string creditsText = "MAMIE CUISINE\n\n" +
                    "Equipe de developpement:\n" +
                    "Arnaud Kossea - Game Designer & Developer\n\n" +
                    "Remerciements speciaux:\n" +
                    "Toutes les mamies de Cote d'Ivoire\n" +
                    "pour leur inspiration culinaire\n\n" +
                    "Version " + GameConstants.APP_VERSION;

                _genericPopup.Show(
                    "Credits",
                    creditsText,
                    "Fermer",
                    null
                );
            }
        }

        private void OnBackClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Back button clicked");
            }

            Hide();
        }

        private void OnResetProgressClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Reset progress clicked");
            }

            if (_genericPopup != null)
            {
                _genericPopup.Show(
                    "Recommencer a zero",
                    "ATTENTION !\n\n" +
                    "Tout ton progres sera efface :\n" +
                    "- Niveaux et etoiles\n" +
                    "- Cauris\n" +
                    "- Power-ups et ingredients\n" +
                    "- Vies et recompenses\n\n" +
                    "Cette action est irreversible !",
                    "Oui, tout effacer",
                    OnResetProgressConfirmed,
                    "Annuler",
                    null
                );
            }
        }

        private void OnResetProgressConfirmed()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[SettingsScreenUI] Reset progress confirmed — resetting all systems");
            }

            // Reset all progress systems
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.ResetProgress();
            }

            CaurisManager.ResetToDefault();
            InventoryManager.ResetToDefault();
            DailyRewardManager.ResetToDefault();
            LivesManager.ResetToDefault();
            CreditMamieManager.ResetToDefault();
            MamieStarsManager.ResetAll();
            GameSessionService.ResetToDefault();

            PlayerPrefs.Save();

            // Notify all listeners
            GameEvents.Publish(new GameEvents.ProgressResetEvent());

            Debug.Log("[SettingsScreenUI] All progress has been reset");

            // Show confirmation then reload
            void DoReboot()
            {
                if (LoadingOverlay.Instance != null && !LoadingOverlay.Instance.IsFullyVisible)
                    LoadingOverlay.Instance.Show(() => SceneLoader.Instance.LoadScene("Boot"));
                else
                    SceneLoader.Instance.LoadScene("Boot");
            }

            if (_genericPopup != null)
            {
                _genericPopup.Show(
                    "Progres efface",
                    "Ton progres a ete reinitialise.\nLe jeu va redemarrer.",
                    "OK",
                    DoReboot
                );
            }
            else
            {
                DoReboot();
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Loads all settings from PlayerPrefs and applies them to UI.
        /// </summary>
        private void LoadSettings()
        {
            // Load audio volumes
            float musicVolume = PlayerPrefs.GetFloat("MusicVolume", GameConstants.DEFAULT_MUSIC_VOLUME);
            float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", GameConstants.DEFAULT_SFX_VOLUME);
            float voiceVolume = PlayerPrefs.GetFloat("VoiceVolume", GameConstants.DEFAULT_VOICE_VOLUME);

            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.value = musicVolume;
            }

            if (_musicVolumeLabel != null)
            {
                _musicVolumeLabel.text = $"{Mathf.RoundToInt(musicVolume * 100)}%";
            }

            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.value = sfxVolume;
            }

            if (_sfxVolumeLabel != null)
            {
                _sfxVolumeLabel.text = $"{Mathf.RoundToInt(sfxVolume * 100)}%";
            }

            if (_voiceVolumeSlider != null)
            {
                _voiceVolumeSlider.value = voiceVolume;
            }

            if (_voiceVolumeLabel != null)
            {
                _voiceVolumeLabel.text = $"{Mathf.RoundToInt(voiceVolume * 100)}%";
            }

            // Load vibrations
            bool vibrationsEnabled = PlayerPrefs.GetInt("Vibrations", 1) == 1;
            if (_vibrationsToggle != null)
            {
                _vibrationsToggle.isOn = vibrationsEnabled;
            }
            HapticsManager.HapticsEnabled = vibrationsEnabled;

            // Load notifications
            bool notificationsEnabled = PlayerPrefs.GetInt("Notifications", 1) == 1;
            if (_notificationsToggle != null)
            {
                _notificationsToggle.isOn = notificationsEnabled;
            }

            // Load subtitles
            bool subtitlesEnabled = PlayerPrefs.GetInt("SubtitlesEnabled", 1) == 1;
            if (_subtitlesToggle != null)
            {
                _subtitlesToggle.isOn = subtitlesEnabled;
            }

            // Load language
            _currentLanguage = PlayerPrefs.GetString("Language", "FR");
            UpdateLanguageHighlight();

            // Update account status
            UpdateAccountStatus();

            if (_enableDebugLogs)
            {
                Debug.Log($"[SettingsScreenUI] Settings loaded - Music:{musicVolume}, SFX:{sfxVolume}, Voice:{voiceVolume}, Vibrations:{vibrationsEnabled}, Language:{_currentLanguage}");
            }
        }

        /// <summary>
        /// Updates the language selection highlight.
        /// </summary>
        private void UpdateLanguageHighlight()
        {
            if (_frenchHighlight != null)
            {
                _frenchHighlight.enabled = _currentLanguage == "FR";
            }

            if (_englishHighlight != null)
            {
                _englishHighlight.enabled = _currentLanguage == "EN";
            }
        }

        /// <summary>
        /// Updates the account status text based on linked accounts.
        /// </summary>
        private void UpdateAccountStatus()
        {
            if (_accountStatusText != null)
            {
                // TODO: Check actual account linking status
                _accountStatusText.text = "Compte local";
            }
        }

        /// <summary>
        /// Updates the version text display.
        /// </summary>
        private void UpdateVersionDisplay()
        {
            if (_versionText != null)
            {
                _versionText.text = $"v{GameConstants.APP_VERSION}";
            }
        }

        #endregion
    }
}
