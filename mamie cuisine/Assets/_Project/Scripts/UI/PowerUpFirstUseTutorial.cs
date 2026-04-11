using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Shows a one-time tutorial overlay the first time a player uses each power-up type.
    /// Uses PlayerPrefs to track which tutorials have been shown.
    /// Subscribes to PowerUpActivatedEvent.
    ///
    /// Setup: Attach to a Canvas GameObject with overlay panel, title text, description text,
    /// and a "Got it!" dismiss button.
    /// </summary>
    public class PowerUpFirstUseTutorial : MonoBehaviour
    {
        [SerializeField] private GameObject _overlayPanel;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Button _dismissButton;

        private const string PREF_PREFIX = "PowerUpTutorialSeen_";

        private void Awake()
        {
            if (_dismissButton != null)
                _dismissButton.onClick.AddListener(Dismiss);

            if (_overlayPanel != null)
                _overlayPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_dismissButton != null)
                _dismissButton.onClick.RemoveListener(Dismiss);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            string description = "";
            if (System.Enum.TryParse<PowerUpType>(evt.PowerUpType, out var type))
                description = PowerUpTypeHelper.GetDescription(type);
            TryShowTutorial(evt.PowerUpType, description);
        }

        private void TryShowTutorial(string key, string description)
        {
            if (string.IsNullOrEmpty(key)) return;

            string prefKey = PREF_PREFIX + key;
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;

            // Mark as seen
            PlayerPrefs.SetInt(prefKey, 1);
            PlayerPrefs.Save();

            Show(key, description);
        }

        private void Show(string title, string description)
        {
            if (_titleText != null)
                _titleText.text = title;

            if (_descriptionText != null)
                _descriptionText.text = description;

            if (_overlayPanel != null)
                _overlayPanel.SetActive(true);

            // Pause game during tutorial
            Time.timeScale = 0f;
        }

        private void Dismiss()
        {
            if (_overlayPanel != null)
                _overlayPanel.SetActive(false);

            Time.timeScale = 1f;
        }

    }
}
