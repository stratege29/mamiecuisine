using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Cahier de Recettes (Recipe Book) screen.
    /// Displays all recipes as scrollable pages with unlock progress.
    /// </summary>
    public class CahierRecettesUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _bookPanel;
        [SerializeField] private ScrollRect _pageScrollRect;
        [SerializeField] private RectTransform _pageContainer;
        [SerializeField] private RecipePageUI _recipePagePrefab;

        [Header("Progress")]
        [SerializeField] private Text _collectionCounterText;

        [Header("Navigation")]
        [SerializeField] private Button _backButton;

        [Header("Level Data")]
        [Tooltip("All level configs, assigned via inspector or editor tool.")]
        [SerializeField] private SO_LevelConfig[] _allLevels;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private List<RecipePageUI> _pages = new List<RecipePageUI>();
        private int _unlockedCount;

        private static readonly Dictionary<string, string> _mamieComments = new Dictionary<string, string>()
        {
            { "Alloco", "Le secret c'est l'huile bien chaude !" },
            { "Attieke Poisson", "Le poisson doit etre bien frais oh !" },
            { "Garba", "Le thon, c'est a Adjame qu'on trouve le meilleur !" },
            { "Placali sauce graine", "Il faut bien tourner le placali !" },
            { "Kedjenou", "On ne souleve pas le couvercle !" },
            { "Foutou igname", "L'igname, c'est la force de la femme ivoirienne !" },
            { "Riz gras", "Le riz doit boire toute la sauce !" },
            { "Sauce claire", "Le gombo doit filer comme il faut !" },
            { "Choukouya", "La braise, c'est tout un art !" },
            { "Poisson braise", "Le poisson, tu le retournes une seule fois !" },
            { "Kabato", "C'est le plat des champions de Bouake !" },
            { "To sauce dah", "Le to, c'est le Nord qui connait ca !" },
            { "Riz sauce graine", "La graine de palme, c'est l'or rouge !" },
            { "Foutou banane", "Pile bien, pile fort !" },
            { "Sauce arachide", "L'arachide grille, c'est la cle !" }
        };

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_backButton != null)
            {
                _backButton.onClick.AddListener(OnBackButtonClicked);
            }

            if (_bookPanel != null)
            {
                _bookPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.RecipeUnlockedEvent>(OnRecipeUnlocked);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.RecipeUnlockedEvent>(OnRecipeUnlocked);
        }

        private void OnDestroy()
        {
            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(OnBackButtonClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Show the recipe book and rebuild all pages.
        /// </summary>
        public void Show()
        {
            if (_bookPanel != null)
            {
                _bookPanel.SetActive(true);
            }

            RefreshPages();
            UpdateCollectionCounter();

            if (_enableDebugLogs)
            {
                Debug.Log($"[CahierRecettesUI] Showing with {_pages.Count} recipes, {_unlockedCount} unlocked");
            }
        }

        /// <summary>
        /// Hide the recipe book.
        /// </summary>
        public void Hide()
        {
            if (_bookPanel != null)
            {
                _bookPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Rebuild all recipe pages from level configs.
        /// </summary>
        public void RefreshPages()
        {
            if (_pageContainer == null || _recipePagePrefab == null)
            {
                Debug.LogError("[CahierRecettesUI] Missing pageContainer or recipePagePrefab");
                return;
            }

            ClearPages();

            if (_allLevels == null || _allLevels.Length == 0)
            {
                Debug.LogWarning("[CahierRecettesUI] No level configs assigned");
                return;
            }

            _unlockedCount = 0;

            for (int i = 0; i < _allLevels.Length; i++)
            {
                SO_LevelConfig config = _allLevels[i];
                if (config == null) continue;

                RecipePageUI page = Instantiate(_recipePagePrefab, _pageContainer);
                if (page == null) continue;

                int levelNumber = config.levelNumber;
                bool isUnlocked = false;
                int bestStars = 0;
                int bestScore = 0;

                if (LevelManager.HasInstance)
                {
                    isUnlocked = LevelManager.Instance.IsLevelUnlocked(levelNumber);
                    bestStars = LevelManager.Instance.GetBestStars(levelNumber);
                    bestScore = LevelManager.Instance.GetBestScore(levelNumber);
                }

                if (isUnlocked)
                {
                    _unlockedCount++;
                }

                // Get data from dish
                string dishName = config.dish != null ? config.dish.dishName : $"Recette {levelNumber}";
                string cityName = config.dish != null ? config.dish.cityName : "";
                List<string> ingredients = config.dish != null ? config.dish.requiredIngredients : new List<string>();

                page.Configure(levelNumber, dishName, cityName, ingredients, isUnlocked, bestStars, bestScore);

                // Set Mamie comment
                if (_mamieComments.TryGetValue(dishName, out string comment))
                {
                    page.SetMamieComment(comment);
                }
                else
                {
                    page.SetMamieComment("Mamie te regarde cuisiner...");
                }

                _pages.Add(page);
            }
        }

        /// <summary>
        /// Scroll to a specific recipe page by level number.
        /// </summary>
        public void ScrollToRecipe(int levelNumber)
        {
            if (_pageScrollRect == null || _pages.Count == 0) return;

            int pageIndex = -1;
            for (int i = 0; i < _allLevels.Length; i++)
            {
                if (_allLevels[i] != null && _allLevels[i].levelNumber == levelNumber)
                {
                    pageIndex = i;
                    break;
                }
            }

            if (pageIndex < 0 || pageIndex >= _pages.Count) return;

            float normalizedPos = 1f - ((float)pageIndex / Mathf.Max(1, _pages.Count - 1));
            _pageScrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPos);
        }

        #endregion

        #region Private Methods

        private void ClearPages()
        {
            foreach (var page in _pages)
            {
                if (page != null) Destroy(page.gameObject);
            }
            _pages.Clear();
        }

        private void UpdateCollectionCounter()
        {
            if (_collectionCounterText == null) return;
            int total = _allLevels != null ? _allLevels.Length : 0;
            _collectionCounterText.text = $"{_unlockedCount}/{total} recettes debloquees";
        }

        private void OnBackButtonClicked()
        {
            Hide();
        }

        private void OnRecipeUnlocked(GameEvents.RecipeUnlockedEvent evt)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[CahierRecettesUI] Recipe unlocked: {evt.DishName}");
            }

            RefreshPages();
            UpdateCollectionCounter();
            ScrollToRecipe(evt.LevelNumber);

            // Simple unlock animation
            int pageIndex = evt.LevelNumber - 1;
            if (pageIndex >= 0 && pageIndex < _pages.Count && _pages[pageIndex] != null)
            {
                StartCoroutine(ScalePunchCoroutine(_pages[pageIndex].transform));
            }
        }

        private IEnumerator ScalePunchCoroutine(Transform target)
        {
            Vector3 original = target.localScale;
            Vector3 punch = original * 1.15f;
            float halfDuration = 0.15f;
            float elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                target.localScale = Vector3.Lerp(original, punch, elapsed / halfDuration);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                target.localScale = Vector3.Lerp(punch, original, elapsed / halfDuration);
                yield return null;
            }

            target.localScale = original;
        }

        #endregion
    }
}
