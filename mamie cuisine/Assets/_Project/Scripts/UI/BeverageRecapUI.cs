using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    public class BeverageRecapUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _recapPanel;
        [SerializeField] private TextMeshProUGUI _beverageNameText;
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _bonusText;
        [SerializeField] private Image[] _starImages;
        [SerializeField] private Sprite _starFilled;
        [SerializeField] private Sprite _starEmpty;

        [Header("Mamie")]
        [SerializeField] private TextMeshProUGUI _mamieDialogueText;

        [Header("Buttons")]
        [SerializeField] private Button _continueButton;

        [Header("Result Visuals")]
        [SerializeField] private GameObject _victoryVisuals;
        [SerializeField] private GameObject _defeatVisuals;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            if (_continueButton != null)
                _continueButton.onClick.RemoveListener(OnContinueClicked);
        }

        private void Start()
        {
            if (_recapPanel != null)
                _recapPanel.SetActive(false);
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            Show(evt.IsSuccess, evt.StarsEarned, evt.Score);
        }

        public void Show(bool isSuccess, int stars, int score)
        {
            if (_recapPanel != null)
                _recapPanel.SetActive(true);

            if (_victoryVisuals != null)
                _victoryVisuals.SetActive(isSuccess);
            if (_defeatVisuals != null)
                _defeatVisuals.SetActive(!isSuccess);

            if (_scoreText != null)
                _scoreText.text = score.ToString("N0");

            if (_starImages != null)
            {
                for (int i = 0; i < _starImages.Length; i++)
                {
                    if (_starImages[i] != null)
                        _starImages[i].sprite = i < stars ? _starFilled : _starEmpty;
                }
            }

            if (_bonusText != null)
            {
                float bonus = stars switch
                {
                    3 => 35f,
                    2 => 20f,
                    1 => 10f,
                    _ => isSuccess ? 5f : 0f
                };
                _bonusText.text = bonus > 0 ? $"+{bonus}% bonus" : "";
            }
        }

        public void SetBeverageName(string name)
        {
            if (_beverageNameText != null)
                _beverageNameText.text = name;
        }

        public void SetMamieDialogue(string dialogue)
        {
            if (_mamieDialogueText != null)
                _mamieDialogueText.text = dialogue;
        }

        private void OnContinueClicked()
        {
            if (_recapPanel != null)
                _recapPanel.SetActive(false);
        }

        public void Hide()
        {
            if (_recapPanel != null)
                _recapPanel.SetActive(false);
        }
    }
}
