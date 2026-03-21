using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pre-stage power-up selection screen.
    /// Shows 9 power-up catalog slots + 3 legendary slots.
    /// Bottom bar shows 4 equipped slots where items fly in/out on equip/unequip.
    /// Player can equip multiple power-ups (up to 4 total: power-ups + legendaries).
    ///
    /// Configured via SendMessage("Configure", Action callback) from LevelFlowManager.
    /// </summary>
    public class PowerUpSelectionUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Power-Up Slots (9 total)")]
        [SerializeField] private Button _poussePousseButton;
        [SerializeField] private Button _allumeFeuButton;
        [SerializeField] private Button _melangeurButton;
        [SerializeField] private Button _oeilDeMamieButton;
        [SerializeField] private Button _panierDAvanceButton;
        [SerializeField] private Button _pilonButton;
        [SerializeField] private Button _mainDeMamieButton;
        [SerializeField] private Button _sablierButton;
        [SerializeField] private Button _derniereChanceButton;

        [Header("Power-Up Slot Labels")]
        [SerializeField] private Text _poussePousseLabel;
        [SerializeField] private Text _allumeFeuLabel;
        [SerializeField] private Text _melangeurLabel;
        [SerializeField] private Text _oeilDeMamieLabel;
        [SerializeField] private Text _panierDAvanceLabel;
        [SerializeField] private Text _pilonLabel;
        [SerializeField] private Text _mainDeMamieLabel;
        [SerializeField] private Text _sablierLabel;
        [SerializeField] private Text _derniereChanceLabel;

        [Header("Legendary Slots (3 total)")]
        [SerializeField] private Button _adjovanButton;
        [SerializeField] private Button _kankankanButton;
        [SerializeField] private Button _selDuVillageButton;

        [Header("Legendary Slot Labels")]
        [SerializeField] private Text _adjovanLabel;
        [SerializeField] private Text _kankankanLabel;
        [SerializeField] private Text _selDuVillageLabel;

        [Header("Control Buttons")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _skipButton;

        [Header("Selection Indicators (optional)")]
        [SerializeField] private GameObject _powerUpSelectionHighlight;
        [SerializeField] private GameObject _legendarySelectionHighlight;

        [Header("Cauris Display")]
        [SerializeField] private Text _caurisText;

        [Header("Equipped Slots (4 bottom slots)")]
        [SerializeField] private Image[] _equippedSlotIcons = new Image[4];
        [SerializeField] private Text[] _equippedSlotLabels = new Text[4];
        [SerializeField] private GameObject[] _equippedSlotRoots = new GameObject[4];

        [Header("Animation")]
        [SerializeField] private float _flyDuration = 0.35f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action<PowerUpType, LegendaryIngredientType> _onSelectionComplete;
        private PowerUpType _selectedPowerUp = PowerUpType.None;
        private LegendaryIngredientType _selectedLegendary = LegendaryIngredientType.None;

        // Equipped items list (max 4 total: any mix of power-ups and legendaries)
        private struct EquippedItem
        {
            public PowerUpType powerUp;
            public LegendaryIngredientType legendary;
            public bool IsPowerUp => powerUp != PowerUpType.None;
            public bool IsLegendary => legendary != LegendaryIngredientType.None;
            public bool IsEmpty => !IsPowerUp && !IsLegendary;
        }

        private EquippedItem[] _equippedItems = new EquippedItem[4];

        // Map catalog button → its RectTransform for fly animation source
        private readonly Dictionary<PowerUpType, RectTransform> _puButtonRects = new();
        private readonly Dictionary<LegendaryIngredientType, RectTransform> _legButtonRects = new();

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            SetupButton(_poussePousseButton, PowerUpType.PoussePousse);
            SetupButton(_allumeFeuButton, PowerUpType.AllumeFeu);
            SetupButton(_melangeurButton, PowerUpType.Melangeur);
            SetupButton(_oeilDeMamieButton, PowerUpType.OeilDeMamie);
            SetupButton(_panierDAvanceButton, PowerUpType.PanierDAvance);
            SetupButton(_pilonButton, PowerUpType.Pilon);
            SetupButton(_mainDeMamieButton, PowerUpType.MainDeMamie);
            SetupButton(_sablierButton, PowerUpType.Sablier);
            SetupButton(_derniereChanceButton, PowerUpType.DerniereChance);

            SetupLegButton(_adjovanButton, LegendaryIngredientType.Adjovan);
            SetupLegButton(_kankankanButton, LegendaryIngredientType.Kankankan);
            SetupLegButton(_selDuVillageButton, LegendaryIngredientType.SelDuVillage);

            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);
            if (_skipButton != null)
                _skipButton.onClick.AddListener(OnSkipClicked);
        }

        private void SetupButton(Button btn, PowerUpType type)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() => OnPowerUpSlotClicked(type));
            _puButtonRects[type] = btn.GetComponent<RectTransform>();
        }

        private void SetupLegButton(Button btn, LegendaryIngredientType type)
        {
            if (btn == null) return;
            btn.onClick.AddListener(() => OnLegendarySlotClicked(type));
            _legButtonRects[type] = btn.GetComponent<RectTransform>();
        }

        private void OnDestroy()
        {
            Button[] all = { _poussePousseButton, _allumeFeuButton, _melangeurButton,
                _oeilDeMamieButton, _panierDAvanceButton, _pilonButton,
                _mainDeMamieButton, _sablierButton, _derniereChanceButton,
                _adjovanButton, _kankankanButton, _selDuVillageButton,
                _continueButton, _skipButton };
            foreach (var b in all)
                if (b != null) b.onClick.RemoveAllListeners();
        }

        #endregion

        #region Public API

        public void Configure(Action<PowerUpType, LegendaryIngredientType> onSelectionComplete)
        {
            Debug.Log($"[PowerUpSelectionUI] Configure() called. callback null={onSelectionComplete == null}");
            _onSelectionComplete = onSelectionComplete;
            _selectedPowerUp = PowerUpType.None;
            _selectedLegendary = LegendaryIngredientType.None;
            _equippedItems = new EquippedItem[4];

            // Auto-find cauris text if not wired
            if (_caurisText == null)
            {
                foreach (var t in GetComponentsInChildren<Text>(true))
                    if (t.gameObject.name == "CaurisText") { _caurisText = t; break; }
            }

            // Auto-find equipped slot UI elements if not wired
            AutoFindEquippedSlots();

            RefreshAllSlots();
            RefreshEquippedBar();

            if (_powerUpSelectionHighlight != null) _powerUpSelectionHighlight.SetActive(false);
            if (_legendarySelectionHighlight != null) _legendarySelectionHighlight.SetActive(false);

            if (_enableDebugLogs)
                Debug.Log("[PowerUpSelectionUI] Configured with callback");
        }

        #endregion

        #region Button Handlers

        private void OnPowerUpSlotClicked(PowerUpType type)
        {
            var progression = PowerUpRewardManager.Instance != null
                ? PowerUpRewardManager.Instance.Progression : null;
            if (!PlayerProgressionTracker.IsPowerUpUnlocked(type, progression))
                return;

            if (type == PowerUpType.DerniereChance)
            {
                OnDerniereChanceSlotClicked();
                return;
            }

            int ownedCount = InventoryManager.GetPowerUpCount(type);

            // If already equipped, unequip
            int equippedIdx = FindEquippedPowerUp(type);
            if (equippedIdx >= 0)
            {
                UnequipFromSlot(equippedIdx, type);
                RefreshAllSlots();
                return;
            }

            // Need to own or purchase first
            if (ownedCount <= 0)
            {
                int cost = PowerUpTypeHelper.GetCost(type);
                if (!InventoryManager.PurchasePowerUp(type))
                {
                    if (_enableDebugLogs)
                        Debug.LogWarning($"[PowerUpSelectionUI] Cannot afford {type}. Cost: {cost}");
                    RefreshAllSlots();
                    return;
                }
                if (_enableDebugLogs)
                    Debug.Log($"[PowerUpSelectionUI] Purchased {type} for {cost} cauris");
            }

            // Find free slot and equip
            int freeSlot = FindFreeSlot();
            if (freeSlot < 0)
            {
                if (_enableDebugLogs)
                    Debug.LogWarning("[PowerUpSelectionUI] All 4 slots full. Unequip something first.");
                RefreshAllSlots();
                return;
            }

            EquipToSlot(freeSlot, type);
            RefreshAllSlots();
        }

        private void OnDerniereChanceSlotClicked()
        {
            int owned = InventoryManager.GetPowerUpCount(PowerUpType.DerniereChance);
            if (owned > 0)
            {
                if (_enableDebugLogs)
                    Debug.Log($"[PowerUpSelectionUI] Derniere Chance already owned ({owned}). Auto-triggered on defeat.");
                return;
            }

            int cost = PowerUpTypeHelper.GetCost(PowerUpType.DerniereChance);
            if (InventoryManager.PurchasePowerUp(PowerUpType.DerniereChance))
            {
                if (_enableDebugLogs)
                    Debug.Log($"[PowerUpSelectionUI] Purchased Derniere Chance for {cost} cauris.");
            }
            RefreshAllSlots();
        }

        private void OnLegendarySlotClicked(LegendaryIngredientType type)
        {
            int ownedCount = InventoryManager.GetLegendaryCount(type);

            // If already equipped, unequip
            int equippedIdx = FindEquippedLegendary(type);
            if (equippedIdx >= 0)
            {
                UnequipLegendaryFromSlot(equippedIdx, type);
                RefreshAllSlots();
                return;
            }

            if (ownedCount <= 0)
            {
                if (_enableDebugLogs)
                    Debug.LogWarning($"[PowerUpSelectionUI] No {type} owned.");
                return;
            }

            int freeSlot = FindFreeSlot();
            if (freeSlot < 0)
            {
                if (_enableDebugLogs)
                    Debug.LogWarning("[PowerUpSelectionUI] All 4 slots full.");
                return;
            }

            EquipLegendaryToSlot(freeSlot, type);
            RefreshAllSlots();
        }

        private void OnContinueClicked()
        {
            // Build selection from equipped slots: first power-up and first legendary found
            _selectedPowerUp = PowerUpType.None;
            _selectedLegendary = LegendaryIngredientType.None;
            for (int i = 0; i < 4; i++)
            {
                if (_equippedItems[i].IsPowerUp && _selectedPowerUp == PowerUpType.None)
                    _selectedPowerUp = _equippedItems[i].powerUp;
                if (_equippedItems[i].IsLegendary && _selectedLegendary == LegendaryIngredientType.None)
                    _selectedLegendary = _equippedItems[i].legendary;
            }

            Debug.Log($"[PowerUpSelectionUI] CONTINUE pressed. PowerUp={_selectedPowerUp}, Legendary={_selectedLegendary}, callback null={_onSelectionComplete == null}");
            for (int i = 0; i < 4; i++)
                Debug.Log($"[PowerUpSelectionUI] Slot[{i}]: pu={_equippedItems[i].powerUp}, leg={_equippedItems[i].legendary}");

            if (_onSelectionComplete != null)
            {
                _onSelectionComplete.Invoke(_selectedPowerUp, _selectedLegendary);
            }
            else
            {
                Debug.LogError("[PowerUpSelectionUI] _onSelectionComplete is NULL! Configure() was not called.");
            }
            gameObject.SetActive(false);
        }

        private void OnSkipClicked()
        {
            if (_enableDebugLogs)
                Debug.Log("[PowerUpSelectionUI] Skipped");

            _onSelectionComplete?.Invoke(PowerUpType.None, LegendaryIngredientType.None);
            gameObject.SetActive(false);
        }

        #endregion

        #region Equip/Unequip Logic

        private int FindFreeSlot()
        {
            for (int i = 0; i < 4; i++)
                if (_equippedItems[i].IsEmpty) return i;
            return -1;
        }

        private int FindEquippedPowerUp(PowerUpType type)
        {
            for (int i = 0; i < 4; i++)
                if (_equippedItems[i].powerUp == type) return i;
            return -1;
        }

        private int FindEquippedLegendary(LegendaryIngredientType type)
        {
            for (int i = 0; i < 4; i++)
                if (_equippedItems[i].legendary == type) return i;
            return -1;
        }

        private bool IsEquipped(PowerUpType type) => FindEquippedPowerUp(type) >= 0;
        private bool IsEquipped(LegendaryIngredientType type) => FindEquippedLegendary(type) >= 0;

        private void EquipToSlot(int slotIdx, PowerUpType type)
        {
            _equippedItems[slotIdx] = new EquippedItem { powerUp = type };

            // Fly-in animation from catalog button to equipped slot
            if (_puButtonRects.TryGetValue(type, out var sourceRect))
                StartCoroutine(FlyIcon(sourceRect, GetEquippedSlotRect(slotIdx),
                    PowerUpTypeHelper.GetIcon(type), true));

            RefreshEquippedBar();
            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSelectionUI] Equipped {type} -> slot {slotIdx}");
        }

        private void UnequipFromSlot(int slotIdx, PowerUpType type)
        {
            // Fly-out animation from equipped slot back to catalog
            if (_puButtonRects.TryGetValue(type, out var targetRect))
                StartCoroutine(FlyIcon(GetEquippedSlotRect(slotIdx), targetRect,
                    PowerUpTypeHelper.GetIcon(type), false));

            _equippedItems[slotIdx] = default;
            RefreshEquippedBar();
            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSelectionUI] Unequipped {type} from slot {slotIdx}");
        }

        private void EquipLegendaryToSlot(int slotIdx, LegendaryIngredientType type)
        {
            _equippedItems[slotIdx] = new EquippedItem { legendary = type };

            if (_legButtonRects.TryGetValue(type, out var sourceRect))
                StartCoroutine(FlyIcon(sourceRect, GetEquippedSlotRect(slotIdx),
                    PowerUpTypeHelper.GetIcon(type), true));

            RefreshEquippedBar();
            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSelectionUI] Equipped legendary {type} -> slot {slotIdx}");
        }

        private void UnequipLegendaryFromSlot(int slotIdx, LegendaryIngredientType type)
        {
            if (_legButtonRects.TryGetValue(type, out var targetRect))
                StartCoroutine(FlyIcon(GetEquippedSlotRect(slotIdx), targetRect,
                    PowerUpTypeHelper.GetIcon(type), false));

            _equippedItems[slotIdx] = default;
            RefreshEquippedBar();
            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSelectionUI] Unequipped legendary {type} from slot {slotIdx}");
        }

        #endregion

        #region Fly-In Animation

        private RectTransform GetEquippedSlotRect(int idx)
        {
            if (_equippedSlotRoots != null && idx < _equippedSlotRoots.Length && _equippedSlotRoots[idx] != null)
                return _equippedSlotRoots[idx].GetComponent<RectTransform>();
            return null;
        }

        private IEnumerator FlyIcon(RectTransform from, RectTransform to, Sprite icon, bool isEquip)
        {
            if (from == null || to == null || icon == null) yield break;

            // Create temporary flying icon
            var flyGO = new GameObject("FlyIcon");
            flyGO.transform.SetParent(transform, false);
            var flyRect = flyGO.AddComponent<RectTransform>();
            var flyImg = flyGO.AddComponent<Image>();
            flyImg.sprite = icon;
            flyImg.raycastTarget = false;
            flyRect.sizeDelta = new Vector2(48, 48);

            // Convert positions to local space of this canvas
            Vector3 startWorld = from.position;
            Vector3 endWorld = to.position;

            float elapsed = 0f;
            float dur = _flyDuration;

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0, 1, elapsed / dur);

                // Lerp position
                flyRect.position = Vector3.Lerp(startWorld, endWorld, t);

                // Scale punch: grow then shrink
                float scale = 1f + 0.3f * Mathf.Sin(t * Mathf.PI);
                flyRect.localScale = Vector3.one * scale;

                // Fade in for equip, fade out for unequip on last 30%
                if (!isEquip && t > 0.7f)
                {
                    float fade = 1f - ((t - 0.7f) / 0.3f);
                    flyImg.color = new Color(1, 1, 1, fade);
                }

                yield return null;
            }

            Destroy(flyGO);
        }

        #endregion

        #region Equipped Bar Display

        private void AutoFindEquippedSlots()
        {
            if (_equippedSlotRoots != null && _equippedSlotRoots.Length == 4
                && _equippedSlotRoots[0] != null) return; // already wired

            _equippedSlotRoots = new GameObject[4];
            _equippedSlotIcons = new Image[4];
            _equippedSlotLabels = new Text[4];

            for (int i = 0; i < 4; i++)
            {
                var go = FindChildRecursive(transform, $"EquippedSlot_{i}");
                if (go == null) continue;
                _equippedSlotRoots[i] = go.gameObject;
                // Icon is first Image child after the slot's own Image
                var images = go.GetComponentsInChildren<Image>(true);
                foreach (var img in images)
                {
                    if (img.gameObject.name == "SlotIcon")
                    {
                        _equippedSlotIcons[i] = img;
                        break;
                    }
                }
                // Label
                var texts = go.GetComponentsInChildren<Text>(true);
                foreach (var txt in texts)
                {
                    if (txt.gameObject.name == "SlotLabel")
                    {
                        _equippedSlotLabels[i] = txt;
                        break;
                    }
                }
            }
        }

        private void RefreshEquippedBar()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_equippedSlotRoots == null || i >= _equippedSlotRoots.Length
                    || _equippedSlotRoots[i] == null) continue;

                var item = _equippedItems[i];

                if (item.IsEmpty)
                {
                    // Show empty "+"
                    if (_equippedSlotIcons != null && i < _equippedSlotIcons.Length && _equippedSlotIcons[i] != null)
                    {
                        _equippedSlotIcons[i].gameObject.SetActive(false);
                    }
                    if (_equippedSlotLabels != null && i < _equippedSlotLabels.Length && _equippedSlotLabels[i] != null)
                    {
                        _equippedSlotLabels[i].text = "+";
                        _equippedSlotLabels[i].color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
                    }
                }
                else
                {
                    Sprite icon = null;
                    string name = "";
                    if (item.IsPowerUp)
                    {
                        icon = PowerUpTypeHelper.GetIcon(item.powerUp);
                        name = PowerUpTypeHelper.GetDisplayName(item.powerUp);
                    }
                    else if (item.IsLegendary)
                    {
                        icon = PowerUpTypeHelper.GetIcon(item.legendary);
                        name = PowerUpTypeHelper.GetDisplayName(item.legendary);
                    }

                    if (_equippedSlotIcons != null && i < _equippedSlotIcons.Length && _equippedSlotIcons[i] != null)
                    {
                        _equippedSlotIcons[i].gameObject.SetActive(true);
                        _equippedSlotIcons[i].sprite = icon;
                    }
                    if (_equippedSlotLabels != null && i < _equippedSlotLabels.Length && _equippedSlotLabels[i] != null)
                    {
                        _equippedSlotLabels[i].text = name;
                        _equippedSlotLabels[i].color = Color.white;
                    }
                }
            }
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        #endregion

        #region Display Refresh

        private void RefreshAllSlots()
        {
            if (_caurisText != null)
                _caurisText.text = CaurisManager.Balance.ToString();

            RefreshPowerUpSlot(PowerUpType.PoussePousse, _poussePousseLabel, _poussePousseButton);
            RefreshPowerUpSlot(PowerUpType.AllumeFeu, _allumeFeuLabel, _allumeFeuButton);
            RefreshPowerUpSlot(PowerUpType.Melangeur, _melangeurLabel, _melangeurButton);
            RefreshPowerUpSlot(PowerUpType.OeilDeMamie, _oeilDeMamieLabel, _oeilDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.PanierDAvance, _panierDAvanceLabel, _panierDAvanceButton);
            RefreshPowerUpSlot(PowerUpType.Pilon, _pilonLabel, _pilonButton);
            RefreshPowerUpSlot(PowerUpType.MainDeMamie, _mainDeMamieLabel, _mainDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.Sablier, _sablierLabel, _sablierButton);
            RefreshPowerUpSlot(PowerUpType.DerniereChance, _derniereChanceLabel, _derniereChanceButton);

            RefreshLegendarySlot(LegendaryIngredientType.Adjovan, _adjovanLabel, _adjovanButton);
            RefreshLegendarySlot(LegendaryIngredientType.Kankankan, _kankankanLabel, _kankankanButton);
            RefreshLegendarySlot(LegendaryIngredientType.SelDuVillage, _selDuVillageLabel, _selDuVillageButton);
        }

        private void RefreshPowerUpSlot(PowerUpType type, Text label, Button button)
        {
            if (label == null || button == null) return;

            var progression = PowerUpRewardManager.Instance != null
                ? PowerUpRewardManager.Instance.Progression : null;
            bool isUnlocked = PlayerProgressionTracker.IsPowerUpUnlocked(type, progression);

            if (!isUnlocked)
            {
                int unlockLevel = progression != null ? progression.GetUnlockLevel(type) : -1;
                label.text = unlockLevel > 0 ? $"Niv. {unlockLevel}" : "Verrouille";
                button.interactable = false;
                label.color = new Color(0.5f, 0.5f, 0.5f);
                return;
            }

            label.color = Color.white;
            int owned = InventoryManager.GetPowerUpCount(type);
            int cost = PowerUpTypeHelper.GetCost(type);
            bool equipped = IsEquipped(type);

            if (equipped)
            {
                label.text = "EQUIPE";
                label.color = new Color(0.3f, 1f, 0.4f);
                button.interactable = true; // click to unequip
            }
            else if (owned > 0)
            {
                label.text = $"x{owned} - Equiper";
                button.interactable = true;
            }
            else
            {
                bool canAfford = CaurisManager.CanAfford(cost);
                label.text = canAfford ? $"{cost}c - Acheter" : $"{cost}c";
                button.interactable = canAfford;
            }
        }

        private void RefreshLegendarySlot(LegendaryIngredientType type, Text label, Button button)
        {
            if (label == null || button == null) return;

            int owned = InventoryManager.GetLegendaryCount(type);
            bool equipped = IsEquipped(type);

            if (equipped)
            {
                label.text = "EQUIPE";
                label.color = new Color(0.8f, 0.5f, 1f);
                button.interactable = true;
            }
            else if (owned > 0)
            {
                label.text = $"x{owned} - Equiper";
                label.color = Color.white;
                button.interactable = true;
            }
            else
            {
                label.text = "Aucun";
                label.color = new Color(0.5f, 0.5f, 0.5f);
                button.interactable = false;
            }
        }

        #endregion
    }
}
