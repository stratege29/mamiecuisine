using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// A single recipe page in the Cahier de Recettes.
    /// Displays dish info, ingredients, Mamie's comment, and best score.
    /// Shows locked overlay if recipe not yet unlocked.
    /// </summary>
    public class RecipePageUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Recipe Content")]
        [SerializeField] private Image _dishImage;
        [SerializeField] private TextMeshProUGUI _dishNameText;
        [SerializeField] private TextMeshProUGUI _cityNameText;
        [SerializeField] private TextMeshProUGUI _ingredientListText;
        [SerializeField] private TextMeshProUGUI _recipeDescriptionText;
        [SerializeField] private TextMeshProUGUI _mamieCommentText;

        [Header("Progress")]
        [SerializeField] private Image[] _starImages;
        [SerializeField] private TextMeshProUGUI _bestScoreText;

        [Header("Interaction")]
        [SerializeField] private Button _replayButton;

        [Header("Stamp Animation")]
        [SerializeField] private RectTransform _contentPanel;
        [SerializeField] private Image _unlockFlash;

        [Header("Locked State")]
        [SerializeField] private GameObject _lockedOverlay;
        [SerializeField] private Image _lockedIcon;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        #endregion

        #region Private State

        private int _levelNumber = -1;
        private bool _isUnlocked = false;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            if (_replayButton != null)
            {
                _replayButton.onClick.AddListener(OnReplayButtonClicked);
            }
        }

        private void OnDestroy()
        {
            if (_replayButton != null)
            {
                _replayButton.onClick.RemoveListener(OnReplayButtonClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Configure this recipe page with level data.
        /// </summary>
        /// <param name="levelNumber">Level/recipe number</param>
        /// <param name="dishName">Name of the dish</param>
        /// <param name="cityName">City where dish is from</param>
        /// <param name="ingredients">List of ingredient names</param>
        /// <param name="isUnlocked">Whether recipe is unlocked</param>
        /// <param name="bestStars">Best star rating achieved (0-3)</param>
        /// <param name="bestScore">Best score achieved</param>
        public void Configure(int levelNumber, string dishName, string cityName, System.Collections.Generic.List<string> ingredients, bool isUnlocked, int bestStars, int bestScore)
        {
            _levelNumber = levelNumber;
            _isUnlocked = isUnlocked;

            if (_enableDebugLogs)
            {
                Debug.Log($"[RecipePageUI] Configuring recipe page {levelNumber}: {dishName}, unlocked={isUnlocked}");
            }

            // Set dish name
            if (_dishNameText != null)
            {
                _dishNameText.text = dishName;
            }

            // Set city name
            if (_cityNameText != null)
            {
                _cityNameText.text = cityName;
            }

            if (isUnlocked)
            {
                // Show unlocked content
                ShowUnlockedContent(ingredients, bestStars, bestScore);
            }
            else
            {
                // Show locked state
                ShowLockedContent();
            }
        }

        /// <summary>
        /// Set Mamie's handwritten comment/tip for this recipe.
        /// </summary>
        public void SetMamieComment(string comment)
        {
            if (_mamieCommentText != null)
            {
                _mamieCommentText.text = comment;
            }
        }

        /// <summary>
        /// Plays a stamp-like unlock animation: the page content scales up dramatically
        /// then slams down with a shake, simulating a rubber stamp being pressed.
        /// </summary>
        public void PlayStampUnlockAnimation()
        {
            if (_contentPanel == null) return;

            var seq = DOTween.Sequence();

            // 1. Scale up dramatically (stamp lifted)
            seq.Append(_contentPanel.DOScale(1.4f, 0.15f).SetEase(Ease.OutQuad));

            // 2. Slam down (stamp pressed)
            seq.Append(_contentPanel.DOScale(1.0f, 0.08f).SetEase(Ease.InQuad));

            // 3. Shake on impact
            seq.Append(_contentPanel.DOShakePosition(0.3f, 8f, 20, 90f, false, true));

            // 4. Brief flash (white overlay alpha 0→0.6→0)
            if (_unlockFlash != null)
            {
                seq.Join(_unlockFlash.DOFade(0.6f, 0.05f));
                seq.Append(_unlockFlash.DOFade(0f, 0.25f));
            }
        }

        #endregion

        #region Private Methods

        private void ShowUnlockedContent(System.Collections.Generic.List<string> ingredients, int bestStars, int bestScore)
        {
            // Hide locked overlay
            if (_lockedOverlay != null)
            {
                _lockedOverlay.SetActive(false);
            }

            // Build ingredient list text
            if (_ingredientListText != null && ingredients != null)
            {
                string ingredientList = "Ingredients:\n";
                for (int i = 0; i < ingredients.Count; i++)
                {
                    ingredientList += $"- {ingredients[i]}\n";
                }
                _ingredientListText.text = ingredientList;
            }

            // Update stars
            if (_starImages != null)
            {
                for (int i = 0; i < _starImages.Length; i++)
                {
                    if (_starImages[i] != null)
                    {
                        _starImages[i].enabled = i < bestStars;
                    }
                }
            }

            // Update best score
            if (_bestScoreText != null)
            {
                _bestScoreText.text = bestScore > 0 ? $"Meilleur score: {bestScore}" : "Pas encore joue";
            }

            // Enable replay button
            if (_replayButton != null)
            {
                _replayButton.interactable = true;
            }
        }

        private void ShowLockedContent()
        {
            // Show locked overlay
            if (_lockedOverlay != null)
            {
                _lockedOverlay.SetActive(true);
            }

            // Hide/clear detail content
            if (_ingredientListText != null)
            {
                _ingredientListText.text = "???";
            }

            if (_recipeDescriptionText != null)
            {
                _recipeDescriptionText.text = "Debloquez ce niveau pour decouvrir la recette !";
            }

            if (_mamieCommentText != null)
            {
                _mamieCommentText.text = "";
            }

            // Hide stars
            if (_starImages != null)
            {
                for (int i = 0; i < _starImages.Length; i++)
                {
                    if (_starImages[i] != null)
                    {
                        _starImages[i].enabled = false;
                    }
                }
            }

            // Clear best score
            if (_bestScoreText != null)
            {
                _bestScoreText.text = "Verrouille";
            }

            // Disable replay button
            if (_replayButton != null)
            {
                _replayButton.interactable = false;
            }
        }

        private void OnReplayButtonClicked()
        {
            if (!_isUnlocked)
            {
                if (_enableDebugLogs)
                {
                    Debug.LogWarning("[RecipePageUI] Cannot replay locked recipe");
                }
                return;
            }

            if (_levelNumber < 0)
            {
                Debug.LogError("[RecipePageUI] Invalid level number for replay");
                return;
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[RecipePageUI] Replaying level {_levelNumber}");
            }

            // Set selected level in LevelManager
            if (LevelManager.HasInstance)
            {
                LevelManager.SelectedLevelNumber = _levelNumber;

                // Multi-scene mode: use MapSceneController to load Gameplay
                var mapController = FindFirstObjectByType<MapSceneController>();
                if (mapController != null)
                {
                    mapController.NavigateToGameplay();
                }
                else if (GameManager.HasInstance)
                {
                    // Legacy fallback
                    GameManager.Instance.ChangeState(GameState.Loading);
                }
                else
                {
                    Debug.LogError("[RecipePageUI] GameManager instance not found");
                }
            }
            else
            {
                Debug.LogError("[RecipePageUI] LevelManager instance not found");
            }
        }

        #endregion
    }
}
