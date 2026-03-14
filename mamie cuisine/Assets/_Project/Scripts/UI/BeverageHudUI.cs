using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD for the Beverage phase.
    /// Uses CanvasGroup for visibility (NOT SetActive) so events stay subscribed
    /// even when the HUD is hidden. The GameObject must remain active.
    ///
    /// Recipe panel is forced to the left side at runtime so existing scene
    /// objects get the new layout without needing to recreate the canvas.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BeverageHudUI : MonoBehaviour
    {
        [Header("Recipe Counters")]
        [SerializeField] private Transform _counterContainer;
        [SerializeField] private GameObject _counterPrefab;

        [Header("Liquid Level")]
        [SerializeField] private Image _liquidFillImage;
        [SerializeField] private Image _dangerOverlay;
        [SerializeField] private float _dangerThreshold = 0.75f;

        [Header("Score")]
        [SerializeField] private TextMeshProUGUI _scoreText;

        [Header("Faucet Status")]
        [SerializeField] private GameObject _frozenIndicator;

        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI _timerText;

        private CanvasGroup _canvasGroup;
        private float _displayedScore;
        private float _targetScore;
        private float _elapsedTime;
        private bool _isActive;
        private readonly Dictionary<string, (TextMeshProUGUI nameLabel, TextMeshProUGUI countLabel)> _ingredientCounters = new();

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            gameObject.SetActive(true);
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.RecipeProgressEvent>(OnRecipeProgress);
            GameEvents.Subscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Subscribe<GameEvents.FaucetFrozenEvent>(OnFaucetFrozen);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.BeverageScoreChangedEvent>(OnBeverageScoreChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.RecipeProgressEvent>(OnRecipeProgress);
            GameEvents.Unsubscribe<GameEvents.LiquidLevelChangedEvent>(OnLiquidLevelChanged);
            GameEvents.Unsubscribe<GameEvents.FaucetFrozenEvent>(OnFaucetFrozen);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.BeverageScoreChangedEvent>(OnBeverageScoreChanged);
        }

        private void Update()
        {
            if (!_isActive) return;

            _elapsedTime += Time.deltaTime;
            if (_timerText != null)
            {
                int seconds = Mathf.FloorToInt(_elapsedTime);
                _timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }

            if (_scoreText != null && _displayedScore != _targetScore)
            {
                _displayedScore = Mathf.MoveTowards(_displayedScore, _targetScore, Time.deltaTime * 500f);
                _scoreText.text = Mathf.RoundToInt(_displayedScore).ToString("N0");
            }
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = true;
            _elapsedTime = 0f;
            _displayedScore = 0f;
            _targetScore = 0f;

            ClearIngredientCounters();
            ForceRecipeContainerToLeft();
            Show();

            if (_frozenIndicator != null)
                _frozenIndicator.SetActive(false);
            if (_dangerOverlay != null)
                _dangerOverlay.gameObject.SetActive(false);
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            _isActive = false;
            Hide();
        }

        /// <summary>
        /// Forces the recipe counter container to left-side vertical layout at runtime,
        /// regardless of how it was set up in the scene.
        /// </summary>
        private void ForceRecipeContainerToLeft()
        {
            if (_counterContainer == null) return;

            var rect = _counterContainer.GetComponent<RectTransform>();
            if (rect == null) return;

            // Position: left side, vertically centered
            rect.anchorMin = new Vector2(0f, 0.25f);
            rect.anchorMax = new Vector2(0f, 0.75f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            rect.sizeDelta = new Vector2(130f, 0f);

            // Switch to vertical layout
            var hlg = _counterContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null) Destroy(hlg);

            var vlg = _counterContainer.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = _counterContainer.gameObject.AddComponent<VerticalLayoutGroup>();

            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(6, 6, 4, 4);

            // Add or update background
            var bgImage = _counterContainer.GetComponent<Image>();
            if (bgImage == null) bgImage = _counterContainer.gameObject.AddComponent<Image>();
            bgImage.color = new Color(0f, 0f, 0f, 0.5f);
        }

        private void OnRecipeProgress(GameEvents.RecipeProgressEvent evt)
        {
            if (!_ingredientCounters.TryGetValue(evt.IngredientName, out var labels))
            {
                labels = CreateIngredientCounter(evt.IngredientName);
                _ingredientCounters[evt.IngredientName] = labels;
            }

            if (labels.countLabel != null)
            {
                labels.countLabel.text = $"{evt.CurrentCount}/{evt.TargetCount}";

                bool complete = evt.CurrentCount >= evt.TargetCount;
                labels.countLabel.color = complete ? new Color(0.3f, 1f, 0.3f) : Color.white;
                if (labels.nameLabel != null)
                    labels.nameLabel.color = complete ? new Color(0.3f, 1f, 0.3f) : new Color(0.85f, 0.75f, 0.5f);
            }
        }

        private void OnBeverageScoreChanged(GameEvents.BeverageScoreChangedEvent evt)
        {
            _targetScore = evt.NewScore;
        }

        private void OnLiquidLevelChanged(GameEvents.LiquidLevelChangedEvent evt)
        {
            if (_liquidFillImage != null)
                _liquidFillImage.fillAmount = evt.CurrentLevel;

            if (_dangerOverlay != null)
                _dangerOverlay.gameObject.SetActive(evt.CurrentLevel >= _dangerThreshold);
        }

        private void OnFaucetFrozen(GameEvents.FaucetFrozenEvent evt)
        {
            if (_frozenIndicator != null)
                _frozenIndicator.SetActive(evt.IsFrozen);
        }

        public void UpdateScore(int score)
        {
            _targetScore = score;
        }

        private (TextMeshProUGUI nameLabel, TextMeshProUGUI countLabel) CreateIngredientCounter(string ingredientName)
        {
            if (_counterContainer == null) return (null, null);

            if (_counterPrefab != null)
            {
                var go = Instantiate(_counterPrefab, _counterContainer);
                go.name = $"Counter_{ingredientName}";
                var tmp = go.GetComponentInChildren<TextMeshProUGUI>();
                return (null, tmp);
            }

            // Strip "Bev." prefix for display
            string displayName = ingredientName;
            if (displayName.StartsWith("Bev."))
                displayName = displayName.Substring(4);

            // Compact row: [Name] [Count]
            var row = new GameObject($"Counter_{ingredientName}");
            row.transform.SetParent(_counterContainer, false);
            var rowRect = row.AddComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(0f, 20f);

            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 2f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;

            var rowLE = row.AddComponent<LayoutElement>();
            rowLE.preferredHeight = 20f;

            // Name label
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(row.transform, false);
            var nameText = nameGO.AddComponent<TextMeshProUGUI>();
            nameText.text = displayName;
            nameText.fontSize = 12f;
            nameText.color = new Color(0.85f, 0.75f, 0.5f);
            nameText.alignment = TextAlignmentOptions.Left;
            var nameLE = nameGO.AddComponent<LayoutElement>();
            nameLE.flexibleWidth = 1f;

            // Count label
            var countGO = new GameObject("Count");
            countGO.transform.SetParent(row.transform, false);
            var countText = countGO.AddComponent<TextMeshProUGUI>();
            countText.text = "0/0";
            countText.fontSize = 12f;
            countText.color = Color.white;
            countText.fontStyle = FontStyles.Bold;
            countText.alignment = TextAlignmentOptions.Right;
            var countLE = countGO.AddComponent<LayoutElement>();
            countLE.preferredWidth = 32f;

            return (nameText, countText);
        }

        private void ClearIngredientCounters()
        {
            if (_counterContainer != null)
            {
                for (int i = _counterContainer.childCount - 1; i >= 0; i--)
                    Destroy(_counterContainer.GetChild(i).gameObject);
            }
            _ingredientCounters.Clear();
        }

        public void Show()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }
        }

        public void Hide()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
            _isActive = false;
        }
    }
}
