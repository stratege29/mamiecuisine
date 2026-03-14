using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Defeat screen displayed when a level is failed.
    ///
    /// Kitchen defeat → shows _retryKitchenButton + _retryMarketButton
    /// Beverage defeat → shows _retryBeverageButton + _retryMarketButton
    ///                   (hides _retryKitchenButton)
    /// </summary>
    public class DefeatScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Header("Buttons — Kitchen defeat")]
        [SerializeField] private Button _retryKitchenButton;

        [Header("Buttons — Beverage defeat")]
        [SerializeField] private Button _retryBeverageButton;

        [Header("Buttons — Always visible")]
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

            if (_retryBeverageButton != null)
                _retryBeverageButton.onClick.AddListener(OnRetryBeverageClicked);

            if (_retryMarketButton != null)
                _retryMarketButton.onClick.AddListener(OnRetryMarketClicked);

            if (_returnToMapButton != null)
                _returnToMapButton.onClick.AddListener(OnReturnToMapClicked);
        }

        private void OnDestroy()
        {
            if (_retryKitchenButton != null)
                _retryKitchenButton.onClick.RemoveListener(OnRetryKitchenClicked);

            if (_retryBeverageButton != null)
                _retryBeverageButton.onClick.RemoveListener(OnRetryBeverageClicked);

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
            bool isBeverage = data.StageName == "Beverage";

            // Message
            if (_messageText != null)
                _messageText.text = isBeverage
                    ? "Le jus a débordé !"
                    : GetFailureMessage(data.Reason);

            // Score
            if (_scoreText != null)
                _scoreText.text = $"Score: {data.Score}";

            // Show the right retry button, hide the other
            if (_retryKitchenButton != null)
                _retryKitchenButton.gameObject.SetActive(!isBeverage);

            if (_retryBeverageButton != null)
                _retryBeverageButton.gameObject.SetActive(isBeverage);

            gameObject.SetActive(true);

            Debug.Log($"[DefeatScreenUI] Stage={data.StageName}, isBeverage={isBeverage}");
        }

        #endregion

        #region Event Handlers

        private void OnRetryKitchenClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Kitchen clicked");
            SendToFlow("OnRetryKitchen");
        }

        private void OnRetryBeverageClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Beverage clicked");
            SendToFlow("OnRetryBeverage");
        }

        private void OnRetryMarketClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Market clicked");
            SendToFlow("OnRetryMarket");
        }

        private void OnReturnToMapClicked()
        {
            Debug.Log("[DefeatScreenUI] Return to Map clicked");
            SendToFlow("OnReturnToMap");
        }

        #endregion

        #region Helpers

        private void SendToFlow(string method)
        {
            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
                flowManager.SendMessage(method, SendMessageOptions.DontRequireReceiver);
            else
                Debug.LogWarning("[DefeatScreenUI] LevelFlowManager not found");

            gameObject.SetActive(false);
        }

        private string GetFailureMessage(KitchenEndReason reason)
        {
            return reason switch
            {
                KitchenEndReason.FireExtinguished => "Le feu s'est éteint !",
                KitchenEndReason.NoMovesLeft     => "Plus de coups possibles !",
                KitchenEndReason.Manual          => "Niveau abandonné",
                _                                => "Échec..."
            };
        }

        #endregion
    }
}
