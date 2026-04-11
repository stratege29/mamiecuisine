using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Individual entry in the Mamie gallery.
    /// Shows portrait, name, city, personality, culinary specialty, and boss stats.
    /// Locked Mamies show a dark silhouette with "?" text.
    /// </summary>
    public class MamieGalleryEntryUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Unlocked State")]
        [SerializeField] private GameObject _unlockedPanel;
        [SerializeField] private Image _portraitImage;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _cityText;
        [SerializeField] private TextMeshProUGUI _personalityText;
        [SerializeField] private TextMeshProUGUI _specialtyText;
        [SerializeField] private TextMeshProUGUI _biographyText;
        [SerializeField] private TextMeshProUGUI _statsText;

        [Header("Locked State")]
        [SerializeField] private GameObject _lockedPanel;
        [SerializeField] private Image _silhouetteImage;
        [SerializeField] private TextMeshProUGUI _lockedText;

        [Header("Expandable Detail")]
        [SerializeField] private GameObject _detailPanel;
        [SerializeField] private Button _entryButton;

        [Header("Reveal Animation")]
        [SerializeField] private CanvasGroup _revealCanvasGroup;

        #endregion

        #region Private State

        private SO_MamieData _mamieData;
        private bool _isUnlocked;
        private bool _isExpanded;

        #endregion

        #region Properties

        public string MamieName => _mamieData != null ? _mamieData.mamieName : "";

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_detailPanel != null)
            {
                _detailPanel.SetActive(false);
            }

            if (_entryButton != null)
            {
                _entryButton.onClick.AddListener(OnEntryClicked);
            }
        }

        private void OnDestroy()
        {
            if (_entryButton != null)
            {
                _entryButton.onClick.RemoveListener(OnEntryClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initializes the entry with Mamie data and unlock state.
        /// </summary>
        public void Initialize(SO_MamieData mamie, bool isUnlocked, int victories, int defeats)
        {
            _mamieData = mamie;
            _isUnlocked = isUnlocked;

            UpdateDisplay(victories, defeats);
        }

        /// <summary>
        /// Refreshes the entry state (called when gallery is reopened).
        /// </summary>
        public void Refresh(bool isUnlocked, int victories, int defeats)
        {
            _isUnlocked = isUnlocked;
            UpdateDisplay(victories, defeats);
        }

        /// <summary>
        /// Expands the detail panel for this entry.
        /// </summary>
        public void Expand()
        {
            if (!_isUnlocked) return;

            _isExpanded = true;
            if (_detailPanel != null)
            {
                _detailPanel.SetActive(true);
            }
        }

        /// <summary>
        /// Collapses the detail panel.
        /// </summary>
        public void Collapse()
        {
            _isExpanded = false;
            if (_detailPanel != null)
            {
                _detailPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Plays the reveal animation when a Mamie is unlocked for the first time.
        /// </summary>
        public void PlayRevealAnimation()
        {
            _isUnlocked = true;
            StartCoroutine(RevealSequence());
        }

        #endregion

        #region Private Methods

        private void UpdateDisplay(int victories, int defeats)
        {
            if (_mamieData == null) return;

            if (_isUnlocked)
            {
                // Show unlocked state
                if (_unlockedPanel != null) _unlockedPanel.SetActive(true);
                if (_lockedPanel != null) _lockedPanel.SetActive(false);

                if (_portraitImage != null) _portraitImage.sprite = _mamieData.portrait;
                if (_nameText != null) _nameText.text = _mamieData.mamieName;
                if (_cityText != null) _cityText.text = _mamieData.cityName;
                if (_personalityText != null) _personalityText.text = _mamieData.personality;
                if (_specialtyText != null) _specialtyText.text = _mamieData.culinarySpecialty;
                if (_biographyText != null) _biographyText.text = _mamieData.biography;
                if (_statsText != null) _statsText.text = $"Victoires: {victories} | Defaites: {defeats}";
            }
            else
            {
                // Show locked state
                if (_unlockedPanel != null) _unlockedPanel.SetActive(false);
                if (_lockedPanel != null) _lockedPanel.SetActive(true);

                if (_lockedText != null) _lockedText.text = "?";
            }
        }

        private void OnEntryClicked()
        {
            if (!_isUnlocked) return;

            if (_isExpanded)
            {
                Collapse();
            }
            else
            {
                Expand();
            }
        }

        private IEnumerator RevealSequence()
        {
            UpdateDisplay(
                PlayerPrefs.GetInt($"Mamie_Victories_{_mamieData.mamieName}", 0),
                PlayerPrefs.GetInt($"Mamie_Defeats_{_mamieData.mamieName}", 0)
            );

            if (_revealCanvasGroup == null) yield break;

            // Flash white then reveal
            _revealCanvasGroup.alpha = 0f;

            float elapsed = 0f;
            float duration = GameConstants.GALLERY_REVEAL_DURATION;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Ease out
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _revealCanvasGroup.alpha = eased;

                yield return null;
            }

            _revealCanvasGroup.alpha = 1f;
        }

        #endregion
    }
}
