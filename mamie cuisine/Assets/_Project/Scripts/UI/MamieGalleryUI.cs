using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Couche 4 - Galerie de Mamies: scrollable list of all Mamie characters.
    /// Shows unlocked Mamies with portrait, name, city, personality, specialty,
    /// and boss fight statistics. Locked Mamies appear as dark silhouettes.
    ///
    /// Features:
    /// - Scrollable list of all Mamies
    /// - Unlocked: full portrait + info
    /// - Locked: dark silhouette with "?"
    /// - Stats: victories/defeats per Mamie
    /// - Reveal animation on first unlock
    /// - Accessible from map (tap Mamie icon)
    /// </summary>
    public class MamieGalleryUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _galleryPanel;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _contentParent;
        [SerializeField] private Button _backButton;
        [SerializeField] private TextMeshProUGUI _titleText;

        [Header("Data")]
        [SerializeField] [Tooltip("All Mamie data assets, in order")]
        private SO_MamieData[] _allMamies;

        [Header("Prefab")]
        [SerializeField] [Tooltip("Prefab for each gallery entry")]
        private MamieGalleryEntryUI _entryPrefab;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private readonly List<MamieGalleryEntryUI> _entries = new List<MamieGalleryEntryUI>();
        private bool _isInitialized;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_galleryPanel != null)
            {
                _galleryPanel.SetActive(false);
            }

            if (_backButton != null)
            {
                _backButton.onClick.AddListener(OnBackClicked);
            }

            if (_titleText != null)
            {
                _titleText.text = "Galerie des Mamies";
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MamieUnlockedEvent>(OnMamieUnlocked);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MamieUnlockedEvent>(OnMamieUnlocked);
        }

        private void OnDestroy()
        {
            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(OnBackClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the gallery screen, populating entries if needed.
        /// </summary>
        public void Show()
        {
            if (!_isInitialized)
            {
                PopulateGallery();
                _isInitialized = true;
            }

            RefreshAllEntries();

            if (_galleryPanel != null)
            {
                _galleryPanel.SetActive(true);
            }

            // Scroll to top
            if (_scrollRect != null)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MamieGalleryUI] Gallery shown.");
            }
        }

        /// <summary>
        /// Hides the gallery screen.
        /// </summary>
        public void Hide()
        {
            if (_galleryPanel != null)
            {
                _galleryPanel.SetActive(false);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MamieGalleryUI] Gallery hidden.");
            }
        }

        /// <summary>
        /// Opens a specific Mamie's entry and scrolls to it.
        /// </summary>
        public void ShowMamieEntry(string mamieName)
        {
            Show();

            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].MamieName == mamieName)
                {
                    _entries[i].Expand();

                    // Scroll to this entry
                    if (_scrollRect != null && _contentParent != null && _entries.Count > 1)
                    {
                        float normalizedPos = 1f - ((float)i / (_entries.Count - 1));
                        _scrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPos);
                    }

                    break;
                }
            }
        }

        #endregion

        #region Private Methods

        private void PopulateGallery()
        {
            if (_allMamies == null || _entryPrefab == null || _contentParent == null) return;

            // Clear existing entries
            foreach (var entry in _entries)
            {
                if (entry != null)
                {
                    Destroy(entry.gameObject);
                }
            }
            _entries.Clear();

            // Create entries
            foreach (var mamie in _allMamies)
            {
                if (mamie == null) continue;

                var entry = Instantiate(_entryPrefab, _contentParent);
                bool isUnlocked = IsMamieUnlocked(mamie.mamieName);
                int victories = GetVictories(mamie.mamieName);
                int defeats = GetDefeats(mamie.mamieName);

                entry.Initialize(mamie, isUnlocked, victories, defeats);
                _entries.Add(entry);
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieGalleryUI] Populated {_entries.Count} entries.");
            }
        }

        private void RefreshAllEntries()
        {
            foreach (var entry in _entries)
            {
                if (entry == null) continue;

                bool isUnlocked = IsMamieUnlocked(entry.MamieName);
                int victories = GetVictories(entry.MamieName);
                int defeats = GetDefeats(entry.MamieName);

                entry.Refresh(isUnlocked, victories, defeats);
            }
        }

        private void OnMamieUnlocked(GameEvents.MamieUnlockedEvent evt)
        {
            // Find and animate the reveal for this Mamie
            foreach (var entry in _entries)
            {
                if (entry != null && entry.MamieName == evt.MamieName)
                {
                    entry.PlayRevealAnimation();
                    break;
                }
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieGalleryUI] Mamie unlocked: {evt.MamieName}");
            }
        }

        private void OnBackClicked()
        {
            Hide();
        }

        /// <summary>
        /// Checks if a Mamie has been beaten (unlocked) via PlayerPrefs.
        /// </summary>
        private static bool IsMamieUnlocked(string mamieName)
        {
            return PlayerPrefs.GetInt($"Mamie_Unlocked_{mamieName}", 0) == 1;
        }

        /// <summary>
        /// Saves that a Mamie has been unlocked.
        /// </summary>
        public static void UnlockMamie(string mamieName)
        {
            PlayerPrefs.SetInt($"Mamie_Unlocked_{mamieName}", 1);
            PlayerPrefs.Save();
        }

        private static int GetVictories(string mamieName)
        {
            return PlayerPrefs.GetInt($"Mamie_Victories_{mamieName}", 0);
        }

        private static int GetDefeats(string mamieName)
        {
            return PlayerPrefs.GetInt($"Mamie_Defeats_{mamieName}", 0);
        }

        /// <summary>
        /// Records a victory against a Mamie.
        /// </summary>
        public static void RecordVictory(string mamieName)
        {
            int count = GetVictories(mamieName) + 1;
            PlayerPrefs.SetInt($"Mamie_Victories_{mamieName}", count);

            if (!IsMamieUnlocked(mamieName))
            {
                UnlockMamie(mamieName);
                GameEvents.Publish(new GameEvents.MamieUnlockedEvent
                {
                    MamieName = mamieName,
                    CityName = ""
                });
            }

            PlayerPrefs.Save();
        }

        /// <summary>
        /// Records a defeat against a Mamie.
        /// </summary>
        public static void RecordDefeat(string mamieName)
        {
            int count = GetDefeats(mamieName) + 1;
            PlayerPrefs.SetInt($"Mamie_Defeats_{mamieName}", count);
            PlayerPrefs.Save();
        }

        #endregion
    }
}
