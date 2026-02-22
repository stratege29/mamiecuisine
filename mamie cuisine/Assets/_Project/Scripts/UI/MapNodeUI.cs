using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Individual level node on the Cote d'Ivoire map.
    /// Shows locked/available/completed states with star display.
    /// </summary>
    public class MapNodeUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private Button _nodeButton;
        [SerializeField] private Text _levelNumberText;
        [SerializeField] private Image _nodeIcon;
        [SerializeField] private Image[] _starImages = new Image[3];
        [SerializeField] private Image _lockIcon;
        [SerializeField] private GameObject _glowEffect;

        [Header("Visual Settings")]
        [SerializeField] private Color _lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        [SerializeField] private Color _availableColor = Color.white;
        [SerializeField] private Color _completedColor = new Color(1f, 0.9f, 0.6f, 1f);
        [SerializeField] private Color _starActiveColor = new Color(1f, 0.84f, 0f, 1f);
        [SerializeField] private Color _starInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f);

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _levelNumber;
        private string _dishName;
        private string _cityName;
        private bool _isUnlocked;
        private bool _isCompleted;
        private int _bestStars;
        private int _bestScore;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_nodeButton != null)
            {
                _nodeButton.onClick.AddListener(OnNodeClicked);
            }
        }

        private void OnDestroy()
        {
            if (_nodeButton != null)
            {
                _nodeButton.onClick.RemoveListener(OnNodeClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Wires all UI references without reflection (IL2CPP-safe).
        /// Call immediately after AddComponent, before BindButtons.
        /// </summary>
        public void Wire(Button nodeButton, Text levelNumberText, Image nodeIcon,
            Image[] starImages, Image lockIcon, GameObject glowEffect)
        {
            _nodeButton = nodeButton;
            _levelNumberText = levelNumberText;
            _nodeIcon = nodeIcon;
            _starImages = starImages;
            _lockIcon = lockIcon;
            _glowEffect = glowEffect;
        }

        /// <summary>
        /// Registers button click listeners. Call after Wire() when the component is
        /// created at runtime (Awake runs before fields are wired).
        /// </summary>
        public void BindButtons()
        {
            if (_nodeButton != null)
                _nodeButton.onClick.AddListener(OnNodeClicked);
        }

        public void Configure(int levelNumber, string dishName, string cityName)
        {
            _levelNumber = levelNumber;
            _dishName = dishName;
            _cityName = cityName;

            if (_levelNumberText != null)
            {
                _levelNumberText.text = levelNumber.ToString();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MapNodeUI] Configured node {levelNumber}: {dishName} ({cityName})");
            }
        }

        public void UpdateState(bool isUnlocked, int bestStars, int bestScore)
        {
            _isUnlocked = isUnlocked;
            _bestStars = bestStars;
            _bestScore = bestScore;
            _isCompleted = bestStars > 0;

            if (!isUnlocked)
                SetLockedVisuals();
            else if (_isCompleted)
                SetCompletedVisuals();
            else
                SetAvailableVisuals();

            UpdateStarDisplay();
        }

        public void SetAsCurrentLevel(bool isCurrent)
        {
            if (_glowEffect != null)
            {
                _glowEffect.SetActive(isCurrent && _isUnlocked);
            }
        }

        #endregion

        #region Visual Updates

        private void SetLockedVisuals()
        {
            if (_lockIcon != null) _lockIcon.gameObject.SetActive(true);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(false);
            if (_nodeIcon != null) _nodeIcon.color = _lockedColor;
            if (_nodeButton != null) _nodeButton.interactable = false;
            if (_glowEffect != null) _glowEffect.SetActive(false);
        }

        private void SetAvailableVisuals()
        {
            if (_lockIcon != null) _lockIcon.gameObject.SetActive(false);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(true);
            if (_nodeIcon != null) _nodeIcon.color = _availableColor;
            if (_nodeButton != null) _nodeButton.interactable = true;
        }

        private void SetCompletedVisuals()
        {
            if (_lockIcon != null) _lockIcon.gameObject.SetActive(false);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(true);
            if (_nodeIcon != null) _nodeIcon.color = _completedColor;
            if (_nodeButton != null) _nodeButton.interactable = true;
        }

        private void UpdateStarDisplay()
        {
            if (_starImages == null) return;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] == null) continue;

                if (!_isUnlocked || !_isCompleted)
                {
                    _starImages[i].gameObject.SetActive(false);
                }
                else
                {
                    _starImages[i].gameObject.SetActive(true);
                    _starImages[i].color = (i < _bestStars) ? _starActiveColor : _starInactiveColor;
                }
            }
        }

        #endregion

        #region Event Handlers

        private void OnNodeClicked()
        {
            if (!_isUnlocked) return;

            if (_enableDebugLogs)
            {
                Debug.Log($"[MapNodeUI] Level {_levelNumber} clicked: {_dishName} ({_cityName})");
            }

            GameEvents.Publish(new GameEvents.MapLevelSelectedEvent
            {
                LevelNumber = _levelNumber,
                DishName = _dishName,
                CityName = _cityName,
                BestStars = _bestStars,
                BestScore = _bestScore
            });
        }

        #endregion
    }
}
