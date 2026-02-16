using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Victory screen displayed when a level is completed successfully.
    /// Shows:
    ///   - "Bravo!" title
    ///   - Dish name
    ///   - Final score (with per-stage breakdown)
    ///   - Star rating (1-3 stars, weakest link rule)
    ///   - Cauris earned
    ///   - "Continuer" and "Niveau Suivant" buttons
    ///
    /// Sprint 10: Enhanced with per-stage score breakdown, fire average display,
    /// and cascade count. Stars use weakest link rule across stages.
    ///
    /// Receives data via ShowVictory(VictoryData) SendMessage call.
    /// </summary>
    public class VictoryScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _dishNameText;
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _caurisText;

        [Header("Sprint 10: Stage Breakdown")]
        [SerializeField] private TextMeshProUGUI _kitchenScoreText;
        [SerializeField] private TextMeshProUGUI _kitchenFireText;
        [SerializeField] private TextMeshProUGUI _kitchenCascadeText;
        [SerializeField] private TextMeshProUGUI _mamieScoreText;
        [SerializeField] private GameObject _mamieBreakdownSection;

        [Header("Star Display")]
        [SerializeField] private GameObject[] _starIcons = new GameObject[3];

        [Header("Buttons")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _nextLevelButton;

        [Header("Animation Settings")]
        [SerializeField] private float _starActivateDelay = 0.2f;

        #endregion

        #region Private State

        private VictoryData _currentData;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.AddListener(OnNextLevelClicked);

            // Initially hide all star icons
            for (int i = 0; i < _starIcons.Length; i++)
            {
                if (_starIcons[i] != null)
                    _starIcons[i].SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_continueButton != null)
                _continueButton.onClick.RemoveListener(OnContinueClicked);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Displays the victory screen with the provided data.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        public void ShowVictory(VictoryData data)
        {
            if (data == null)
            {
                Debug.LogError("[VictoryScreenUI] ShowVictory called with null data");
                return;
            }

            _currentData = data;

            // Set title
            if (_titleText != null)
                _titleText.text = "Bravo!";

            // Set dish name
            if (_dishNameText != null)
                _dishNameText.text = data.DishName;

            // Set total score
            if (_scoreText != null)
                _scoreText.text = $"Score: {data.Score}";

            // Set cauris earned
            if (_caurisText != null)
                _caurisText.text = $"+{data.CaurisEarned} Cauris";

            // Sprint 10: Per-stage breakdown
            if (_kitchenScoreText != null)
                _kitchenScoreText.text = $"Cuisine: {data.KitchenScore} pts";

            if (_kitchenFireText != null)
                _kitchenFireText.text = $"Feu moyen: {data.KitchenAvgFire:F0}%";

            if (_kitchenCascadeText != null)
                _kitchenCascadeText.text = $"Cascades x3+: {data.KitchenCascadeX3}";

            // Mamie breakdown (only if level has Mamie challenge)
            if (_mamieBreakdownSection != null)
                _mamieBreakdownSection.SetActive(data.IncludesMamieChallenge);

            if (_mamieScoreText != null && data.IncludesMamieChallenge)
                _mamieScoreText.text = $"Defi Mamie: {data.MamieScore} pts";

            // Activate stars based on rating (weakest link across stages)
            int starsToShow = Mathf.Clamp(data.Stars, 0, 3);
            for (int i = 0; i < _starIcons.Length; i++)
            {
                if (_starIcons[i] != null)
                {
                    bool shouldShow = i < starsToShow;
                    _starIcons[i].SetActive(shouldShow);
                }
            }

            // Show the victory screen
            gameObject.SetActive(true);

            Debug.Log($"[VictoryScreenUI] Victory displayed: {data.DishName}, Score: {data.Score}, " +
                      $"Stars: {data.Stars} (weakest link), Cauris: +{data.CaurisEarned}");
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when the "Continuer" button is clicked.
        /// Finds the LevelFlowManager and calls OnVictoryContinue.
        /// </summary>
        private void OnContinueClicked()
        {
            Debug.Log("[VictoryScreenUI] Continue button clicked");

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnVictoryContinue", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[VictoryScreenUI] LevelFlowManager not found in scene");
            }

            gameObject.SetActive(false);
        }

        private void OnNextLevelClicked()
        {
            Debug.Log("[VictoryScreenUI] Next level button clicked");

            var flowManager = FindFirstObjectByType<LevelFlowManager>();
            if (flowManager != null)
            {
                flowManager.SendMessage("OnNextLevel", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[VictoryScreenUI] LevelFlowManager not found in scene");
            }

            gameObject.SetActive(false);
        }

        #endregion
    }
}
