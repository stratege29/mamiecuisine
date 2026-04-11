using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Social;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup for adding friends by code and sharing own code.
    /// Includes WhatsApp sharing button for invitations.
    /// </summary>
    public class AddFriendPopupUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;

        [Header("My Code")]
        [SerializeField] private TextMeshProUGUI _myCodeText;
        [SerializeField] private Button _copyCodeButton;
        [SerializeField] private TextMeshProUGUI _copyFeedbackText;

        [Header("Add Friend")]
        [SerializeField] private InputField _codeInput;
        [SerializeField] private Button _addButton;
        [SerializeField] private TextMeshProUGUI _statusText;

        [Header("Sharing")]
        [SerializeField] private Button _shareWhatsAppButton;
        [SerializeField] private Button _shareFacebookButton;

        [Header("Navigation")]
        [SerializeField] private Button _closeButton;

        private void Awake()
        {
            _closeButton.onClick.AddListener(Hide);
            _addButton.onClick.AddListener(OnAddClicked);
            _copyCodeButton.onClick.AddListener(OnCopyCodeClicked);
            _shareWhatsAppButton.onClick.AddListener(OnShareWhatsApp);
            if (_shareFacebookButton != null)
                _shareFacebookButton.onClick.AddListener(OnShareFacebook);

            // Auto-uppercase input
            _codeInput.onValueChanged.AddListener((value) =>
            {
                if (value != value.ToUpper())
                    _codeInput.text = value.ToUpper();
            });

            _codeInput.characterLimit = 6;
        }

        public void Show()
        {
            _root.SetActive(true);
            _statusText.text = "";
            _codeInput.text = "";
            _copyFeedbackText.text = "";

            // Display own friend code
            if (!string.IsNullOrEmpty(FriendManager.MyFriendCode))
            {
                _myCodeText.text = FriendManager.MyFriendCode;
            }
            else
            {
                _myCodeText.text = "...";
                FriendManager.FetchMyFriendCode((success) =>
                {
                    _myCodeText.text = success
                        ? FriendManager.MyFriendCode
                        : "Erreur";
                });
            }
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void OnAddClicked()
        {
            string code = _codeInput.text.Trim().ToUpper();
            if (code.Length != 6)
            {
                _statusText.text = "Le code doit faire 6 caracteres";
                _statusText.color = Color.red;
                return;
            }

            _addButton.interactable = false;
            _statusText.text = "Envoi en cours...";
            _statusText.color = Color.white;

            FriendManager.AddFriend(code, (success, message) =>
            {
                _addButton.interactable = true;
                _statusText.text = message;
                _statusText.color = success ? Color.green : Color.red;

                if (success)
                {
                    _codeInput.text = "";
                }
            });
        }

        private void OnCopyCodeClicked()
        {
            if (!string.IsNullOrEmpty(FriendManager.MyFriendCode))
            {
                GUIUtility.systemCopyBuffer = FriendManager.MyFriendCode;
                _copyFeedbackText.text = "Copie !";
                CancelInvoke(nameof(ClearCopyFeedback));
                Invoke(nameof(ClearCopyFeedback), 2f);
            }
        }

        private void ClearCopyFeedback()
        {
            _copyFeedbackText.text = "";
        }

        private void OnShareWhatsApp()
        {
            if (!string.IsNullOrEmpty(FriendManager.MyFriendCode))
            {
                SharingManager.ShareInvitationWhatsApp(FriendManager.MyFriendCode);
            }
        }

        private void OnShareFacebook()
        {
            SharingManager.ShareInvitationFacebook();
        }
    }
}
