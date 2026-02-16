using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Defeat screen displayed when a level is failed.
    /// Shows:
    ///   - Failure message based on KitchenEndReason
    ///   - Final score
    ///   - Three retry options:
    ///     - "Recommencer la Cuisine" - Retry kitchen phase only
    ///     - "Recommencer le Marché" - Retry entire level from market
    ///     - "Retour à la carte" - Exit to world map
    ///
    /// Receives data via ShowDefeat(DefeatData) SendMessage call.
    /// </summary>
    public class DefeatScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Header("Buttons")]
        [SerializeField] private Button _retryKitchenButton;
        [SerializeField] private Button _retryMarketButton;
        [SerializeField] private Button _returnToMapButton;

        #endregion

        #region Private State

        private DefeatData _currentData;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_retryKitchenButton != null)
                _retryKitchenButton.onClick.AddListener(OnRetryKitchenClicked);

            if (_retryMarketButton != null)
                _retryMarketButton.onClick.AddListener(OnRetryMarketClicked);

            if (_returnToMapButton != null)
                _returnToMapButton.onClick.AddListener(OnReturnToMapClicked);
        }

        private void OnDestroy()
        {
            if (_retryKitchenButton != null)
                _retryKitchenButton.onClick.RemoveListener(OnRetryKitchenClicked);

            if (_retryMarketButton != null)
                _retryMarketButton.onClick.RemoveListener(OnRetryMarketClicked);

            if (_returnToMapButton != null)
                _returnToMapButton.onClick.RemoveListener(OnReturnToMapClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Displays the defeat screen with the provided data.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        public void ShowDefeat(DefeatData data)
        {
            if (data == null)
            {
                Debug.LogError("[DefeatScreenUI] ShowDefeat called with null data");
                return;
            }

            _currentData = data;

            // Set message based on failure reason
            if (_messageText != null)
            {
                string message = GetFailureMessage(data.Reason);
                _messageText.text = message;
            }

            // Set score
            if (_scoreText != null)
                _scoreText.text = $"Score: {data.Score}";

            // Show the defeat screen
            gameObject.SetActive(true);

            Debug.Log($"[DefeatScreenUI] Defeat displayed: Reason={data.Reason}, Score={data.Score}");
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when "Recommencer la Cuisine" button is clicked.
        /// Retries the kitchen phase only (keeps market basket).
        /// </summary>
        private void OnRetryKitchenClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Kitchen clicked");

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnRetryKitchen", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[DefeatScreenUI] LevelFlowManager not found in scene");
            }

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Called when "Recommencer le Marché" button is clicked.
        /// Retries the entire level from the beginning (market phase).
        /// </summary>
        private void OnRetryMarketClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Market clicked");

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnRetryMarket", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[DefeatScreenUI] LevelFlowManager not found in scene");
            }

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Called when "Retour à la carte" button is clicked.
        /// Returns to the world map without retrying.
        /// </summary>
        private void OnReturnToMapClicked()
        {
            Debug.Log("[DefeatScreenUI] Return to Map clicked");

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnReturnToMap", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[DefeatScreenUI] LevelFlowManager not found in scene");
            }

            gameObject.SetActive(false);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Returns a localized failure message based on the KitchenEndReason.
        /// </summary>
        private string GetFailureMessage(KitchenEndReason reason)
        {
            return reason switch
            {
                KitchenEndReason.FireExtinguished => "Le feu s'est éteint !",
                KitchenEndReason.NoMovesLeft => "Plus de coups possibles !",
                KitchenEndReason.Manual => "Niveau abandonné",
                _ => "Échec..."
            };
        }

        #endregion
    }
}
