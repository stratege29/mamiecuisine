using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the Market budget (Cauris countdown).
    /// Shows remaining Cauris with optional progress bar and time bonus animations.
    /// </summary>
    public class BudgetUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI _budgetText;
        [SerializeField] private Slider _budgetSlider; // Optional progress bar
        [SerializeField] private TextMeshProUGUI _bonusText; // Optional time bonus popup

        [Header("Settings")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _lowColor = Color.yellow;
        [SerializeField] private Color _criticalColor = Color.red;
        [SerializeField] private float _lowThreshold = 0.3f; // 30%
        [SerializeField] private float _criticalThreshold = 0.15f; // 15%
        [SerializeField] private float _bonusDisplayDuration = 2f;

        private BudgetManager _budgetManager;
        private float _bonusDisplayTimer;

        /// <summary>
        /// Initializes the budget UI with a BudgetManager reference.
        /// </summary>
        public void Initialize(BudgetManager budgetManager)
        {
            _budgetManager = budgetManager;

            // Subscribe to budget events
            _budgetManager.OnBudgetChanged += OnBudgetChanged;
            _budgetManager.OnTimeBonus += OnTimeBonus;
            _budgetManager.OnBudgetDepleted += OnBudgetDepleted;

            // Initial display
            UpdateDisplay();

            // Hide bonus text initially
            if (_bonusText != null)
                _bonusText.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Handle bonus text fade out
            if (_bonusDisplayTimer > 0f)
            {
                _bonusDisplayTimer -= Time.deltaTime;

                if (_bonusDisplayTimer <= 0f && _bonusText != null)
                {
                    _bonusText.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Called when the budget changes (countdown or bonus).
        /// </summary>
        private void OnBudgetChanged(float currentBudget, float maxBudget)
        {
            UpdateDisplay();
        }

        /// <summary>
        /// Called when a time bonus is added from cascades.
        /// </summary>
        private void OnTimeBonus(int bonusSeconds, int cascadeMultiplier)
        {
            // Display bonus popup
            if (_bonusText != null)
            {
                _bonusText.text = $"+{bonusSeconds}s (x{cascadeMultiplier})";
                _bonusText.gameObject.SetActive(true);
                _bonusDisplayTimer = _bonusDisplayDuration;
            }

            // Optional: Play bonus sound/animation here
        }

        /// <summary>
        /// Called when budget reaches 0.
        /// </summary>
        private void OnBudgetDepleted()
        {
            UpdateDisplay();

            // Optional: Play depletion sound/animation
            Debug.Log("[BudgetUI] Budget depleted!");
        }

        /// <summary>
        /// Updates the budget display (text, slider, color).
        /// </summary>
        private void UpdateDisplay()
        {
            if (_budgetManager == null) return;

            int budgetInt = _budgetManager.GetBudgetInt();
            float budgetPercent = _budgetManager.GetBudgetPercent();

            // Update text
            if (_budgetText != null)
            {
                _budgetText.text = $"{budgetInt}";

                // Change color based on remaining budget
                if (budgetPercent <= _criticalThreshold)
                    _budgetText.color = _criticalColor;
                else if (budgetPercent <= _lowThreshold)
                    _budgetText.color = _lowColor;
                else
                    _budgetText.color = _normalColor;
            }

            // Update slider
            if (_budgetSlider != null)
            {
                _budgetSlider.value = budgetPercent;

                // Change slider fill color
                var fillImage = _budgetSlider.fillRect?.GetComponent<Image>();
                if (fillImage != null)
                {
                    if (budgetPercent <= _criticalThreshold)
                        fillImage.color = _criticalColor;
                    else if (budgetPercent <= _lowThreshold)
                        fillImage.color = _lowColor;
                    else
                        fillImage.color = _normalColor;
                }
            }
        }

        /// <summary>
        /// Shows/hides the budget UI.
        /// </summary>
        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        /// <summary>
        /// Manually refreshes the display.
        /// </summary>
        public void RefreshDisplay()
        {
            UpdateDisplay();
        }

        private void OnDestroy()
        {
            if (_budgetManager != null)
            {
                _budgetManager.OnBudgetChanged -= OnBudgetChanged;
                _budgetManager.OnTimeBonus -= OnTimeBonus;
                _budgetManager.OnBudgetDepleted -= OnBudgetDepleted;
            }
        }
    }
}
