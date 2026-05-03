using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Defeat screen displayed when a level is failed.
    ///
    /// Kitchen defeat → shows _retryKitchenButton + _retryMarketButton
    /// </summary>
    public class DefeatScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Header("Buttons — Kitchen defeat")]
        [SerializeField] private Button _retryKitchenButton;

        [Header("Buttons — Always visible")]
        [SerializeField] private Button _retryMarketButton;
        [SerializeField] private Button _returnToMapButton;

        #endregion

        #region Private State

        private DefeatData _currentData;
        private bool _defeatVisible;

        #endregion

        #region Unity Lifecycle

        private void Update()
        {
            if (!_defeatVisible) return;

            var mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (!clicked)
            {
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    clicked = true;
            }
            if (!clicked) return;

            Vector2 pos = mouse != null ? mouse.position.ReadValue()
                : Touchscreen.current.primaryTouch.position.ReadValue();

            // 3 buttons stacked vertically in the lower half of the screen
            float normY = pos.y / Screen.height;
            float normX = pos.x / Screen.width;

            // Only respond to clicks in the button column (roughly centered)
            if (normX < 0.1f || normX > 0.9f) return;

            if (normY < 0.22f && _returnToMapButton != null)
            {
                OnReturnToMapClicked();
            }
            else if (normY < 0.38f && _retryMarketButton != null)
            {
                OnRetryMarketClicked();
            }
            else if (normY < 0.54f && _retryKitchenButton != null && _retryKitchenButton.gameObject.activeSelf)
            {
                OnRetryKitchenClicked();
            }
        }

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
            _defeatVisible = true;

            // Message
            if (_messageText != null)
                _messageText.text = GetFailureMessage(data.Reason);

            // Score
            if (_scoreText != null)
                _scoreText.text = $"Score: {data.Score}";

            // Show kitchen retry button
            if (_retryKitchenButton != null)
                _retryKitchenButton.gameObject.SetActive(true);

            gameObject.SetActive(true);

            Debug.Log($"[DefeatScreenUI] Stage={data.StageName}");
        }

        #endregion

        #region Event Handlers

        private void OnRetryKitchenClicked()
        {
            Debug.Log("[DefeatScreenUI] Retry Kitchen clicked");
            SendToFlow("OnRetryKitchen");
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
            _defeatVisible = false;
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
