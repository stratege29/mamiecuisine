using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Loading screen displayed during scene transitions and asset loading.
    /// Features a Mamie illustration (goute pose), progress bar, loading text, and random Mamie tips.
    ///
    /// Features:
    /// - Mamie image with subtle sway animation (Mamie goute illustration)
    /// - Progress bar (0-1)
    /// - Loading text label
    /// - Random Mamie-attributed cooking tips (Sprint 12 Couche 5)
    /// </summary>
    public class LoadingScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Mamie character image to animate")]
        private Image _mamieImage;

        [SerializeField] [Tooltip("Progress bar slider (0-1)")]
        private Slider _progressBar;

        [SerializeField] [Tooltip("Loading text label (e.g., 'Chargement...')")]
        private TextMeshProUGUI _loadingText;

        [SerializeField] [Tooltip("Random tip text display")]
        private TextMeshProUGUI _tipText;

        [Header("Tips - Mamie Phrases (Sprint 12 Couche 5)")]
        [SerializeField] [Tooltip("Array of loading tips (Mamie-style phrases)")]
        private string[] _loadingTips = new string[]
        {
            "Mamie Adjoua dit : \"L'alloco est meilleur avec des bananes bien mures !\"",
            "Mamie Affoue dit : \"Le secret du bon attieke ? Du manioc frais !\"",
            "Mamie Lou dit : \"Le garba se mange avec les doigts, c'est tradition !\"",
            "Mamie Awa dit : \"La sauce graine demande de la patience et de l'amour.\"",
            "Mamie Therese dit : \"Le placali se prepare avec de la farine de manioc.\"",
            "Mamie Kadi dit : \"Un bon plat, c'est d'abord de bons ingredients !\"",
            "Mamie Adjoua dit : \"Cuisine avec le coeur, pas seulement avec les mains.\"",
            "Mamie Affoue dit : \"Tu reviens cuisiner ? Ca me fait plaisir !\"",
            "Mamie Lou dit : \"Meme les meilleurs chefs ont commence par bruler le riz...\"",
            "Mamie Awa dit : \"Le feu, c'est comme l'amour, faut l'entretenir !\""
        };

        [Header("Animation")]
        [SerializeField] [Tooltip("Sway animation speed")]
        private float _mamieSwaySpeed = 1f;

        [SerializeField] [Tooltip("Sway animation angle amount (degrees)")]
        private float _mamieSwayAmount = 5f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Quaternion _mamieBaseRotation;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Cache base rotation for Mamie image
            if (_mamieImage != null)
            {
                _mamieBaseRotation = _mamieImage.rectTransform.localRotation;
            }

            // Set default loading text if empty
            if (_loadingText != null && string.IsNullOrEmpty(_loadingText.text))
            {
                _loadingText.text = "Chargement...";
            }

            // Pick a random tip
            if (_tipText != null && _loadingTips != null && _loadingTips.Length > 0)
            {
                int randomIndex = Random.Range(0, _loadingTips.Length);
                _tipText.text = _loadingTips[randomIndex];
            }

            // Initialize progress bar to 0
            if (_progressBar != null)
            {
                _progressBar.value = 0f;
            }

            // Hide initially
            gameObject.SetActive(false);
        }

        private void Update()
        {
            // Animate Mamie sway
            if (_mamieImage != null)
            {
                float swayAngle = Mathf.Sin(Time.time * _mamieSwaySpeed) * _mamieSwayAmount;
                _mamieImage.rectTransform.localRotation = _mamieBaseRotation * Quaternion.Euler(0f, 0f, swayAngle);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the loading screen.
        /// Resets progress to 0 and picks a random tip.
        /// </summary>
        public void Show()
        {
            // Reset progress bar to 0
            if (_progressBar != null)
            {
                _progressBar.value = 0f;
            }

            // Pick a random tip
            if (_tipText != null && _loadingTips != null && _loadingTips.Length > 0)
            {
                int randomIndex = Random.Range(0, _loadingTips.Length);
                _tipText.text = _loadingTips[randomIndex];
            }

            // Activate loading screen
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[LoadingScreenUI] Loading screen shown");
            }
        }

        /// <summary>
        /// Hides the loading screen.
        /// </summary>
        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[LoadingScreenUI] Loading screen hidden");
            }
        }

        /// <summary>
        /// Sets the loading progress bar value.
        /// </summary>
        /// <param name="normalized">Normalized progress (0-1).</param>
        public void SetProgress(float normalized)
        {
            if (_progressBar != null)
            {
                _progressBar.value = Mathf.Clamp01(normalized);
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[LoadingScreenUI] Progress updated: {normalized:F2}");
            }
        }

        #endregion
    }
}
