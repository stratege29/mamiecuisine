using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup shown when the player loses in kitchen (fire extinguished)
    /// and has Derniere Chance items in inventory.
    /// Offers a choice: use a Derniere Chance to continue, or accept defeat.
    ///
    /// Setup:
    /// - Attach to a popup GameObject under the Kitchen HUD canvas
    /// - Assign the two buttons and label in Inspector
    /// - Configured via SendMessage("Configure", Action&lt;bool&gt;) from KitchenGameManager
    ///
    /// The callback receives true if the player chose to use Derniere Chance,
    /// false if they chose to abandon.
    /// </summary>
    public class DerniereChancePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Text showing remaining count (e.g., 'Derniere Chance (x2)')")]
        private TextMeshProUGUI _countText;

        [SerializeField] [Tooltip("'Utiliser' button - use a Derniere Chance")]
        private Button _useButton;

        [SerializeField] [Tooltip("'Abandonner' button - accept defeat")]
        private Button _abandonButton;

        [SerializeField] [Tooltip("Optional description text")]
        private TextMeshProUGUI _descriptionText;

        #endregion

        #region Private State

        private Action<bool> _onResult;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_useButton != null)
                _useButton.onClick.AddListener(OnUseClicked);
            if (_abandonButton != null)
                _abandonButton.onClick.AddListener(OnAbandonClicked);

            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_useButton != null)
                _useButton.onClick.RemoveListener(OnUseClicked);
            if (_abandonButton != null)
                _abandonButton.onClick.RemoveListener(OnAbandonClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the popup with the current Derniere Chance count.
        /// Called via SendMessage from KitchenGameManager.
        /// </summary>
        /// <param name="onResult">Callback: true = use rescue, false = abandon.</param>
        public void Configure(Action<bool> onResult)
        {
            _onResult = onResult;

            int count = PlayerPrefs.GetInt("DerniereChance_Count", 1);

            if (_countText != null)
            {
                _countText.text = $"Derniere Chance (x{count})";
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = $"Le feu s'est eteint ! Utilise une Derniere Chance pour relancer le feu (+{MamieCuisine.Utils.GameConstants.DERNIERE_CHANCE_FIRE_BOOST} feu).";
            }

            if (_useButton != null)
            {
                _useButton.interactable = count > 0;
            }

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Hides the popup.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        #endregion

        #region Button Handlers

        private void OnUseClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke(true);
        }

        private void OnAbandonClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke(false);
        }

        #endregion
    }
}
