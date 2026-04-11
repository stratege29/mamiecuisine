using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pre-stage power-up selection screen.
    /// Shows 10 power-up catalog slots.
    /// Bottom bar shows 3 equipped slots where items fly in/out on equip/unequip.
    /// Player can equip up to 3 power-ups.
    ///
    /// Configured via SendMessage("Configure", Action callback) from LevelFlowManager.
    /// </summary>
    public class PowerUpSelectionUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Power-Up Slots (10 total)")]
        [SerializeField] private Button _eventailDeMamieButton;
        [SerializeField] private Button _oeilDeMamieButton;
        [SerializeField] private Button _charbonArdentButton;
        [SerializeField] private Button _loucheDeMamieButton;
        [SerializeField] private Button _pilonDestructeurButton;
        [SerializeField] private Button _pimentAtomiqueButton;
        [SerializeField] private Button _coupDePouceDeMamieButton;
        [SerializeField] private Button _maggiSecretButton;
        [SerializeField] private Button _canariDeGrandMereButton;
        [SerializeField] private Button _mamieAdjouaButton;

        [Header("Power-Up Slot Labels")]
        [SerializeField] private TextMeshProUGUI _eventailDeMamieLabel;
        [SerializeField] private TextMeshProUGUI _oeilDeMamieLabel;
        [SerializeField] private TextMeshProUGUI _charbonArdentLabel;
        [SerializeField] private TextMeshProUGUI _loucheDeMamieLabel;
        [SerializeField] private TextMeshProUGUI _pilonDestructeurLabel;
        [SerializeField] private TextMeshProUGUI _pimentAtomiqueLabel;
        [SerializeField] private TextMeshProUGUI _coupDePouceDeMamieLabel;
        [SerializeField] private TextMeshProUGUI _maggiSecretLabel;
        [SerializeField] private TextMeshProUGUI _canariDeGrandMereLabel;
        [SerializeField] private TextMeshProUGUI _mamieAdjouaLabel;

        [Header("Control Buttons")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _skipButton;

        [Header("Selection Indicators (optional)")]
        [SerializeField] private GameObject _powerUpSelectionHighlight;

        [Header("Cauris Display")]
        [SerializeField] private TextMeshProUGUI _caurisText;

        [Header("Equipped Slots (3 bottom slots)")]
        [SerializeField] private Image[] _equippedSlotIcons = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _equippedSlotLabels = new TextMeshProUGUI[3];
        [SerializeField] private GameObject[] _equippedSlotRoots = new GameObject[3];

        [Header("Animation")]
        [SerializeField] private float _flyDuration = 0.35f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action<PowerUpType[]> _onSelectionComplete;

        // Equipped power-ups (max 3)
        private PowerUpType[] _equippedItems = new PowerUpType[3];

        // Map catalog button → its RectTransform for fly animation source
        private readonly Dictionary<PowerUpType, RectTransform> _puButtonRects = new();

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            SetupButton(_eventailDeMamieButton, PowerUpType.EventailDeMamie);
            SetupButton(_oeilDeMamieButton, PowerUpType.OeilDeMamie);
            SetupButton(_charbonArdentButton, PowerUpType.CharbonArdent);
            SetupButton(_loucheDeMamieButton, PowerUpType.LoucheDeMamie);
            SetupButton(_pilonDestructeurButton, PowerUpType.PilonDestructeur);
            SetupButton(_pimentAtomiqueButton, PowerUpType.PimentAtomique);
            SetupButton(_coupDePouceDeMamieButton, PowerUpType.CoupDePouceDeMamie);
            SetupButton(_maggiSecretButton, PowerUpType.MaggiSecret);
            SetupButton(_canariDeGrandMereButton, PowerUpType.CanariDeGrandMere);
            SetupButton(_mamieAdjouaButton, PowerUpType.MamieAdjoua);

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

        private void OnDestroy()
        {
            Button[] all = { _eventailDeMamieButton, _oeilDeMamieButton, _charbonArdentButton,
                _loucheDeMamieButton, _pilonDestructeurButton, _pimentAtomiqueButton,
                _coupDePouceDeMamieButton, _maggiSecretButton, _canariDeGrandMereButton,
                _mamieAdjouaButton, _continueButton, _skipButton };
            foreach (var b in all)
                if (b != null) b.onClick.RemoveAllListeners();
        }

        #endregion

        #region Public API

        public void Configure(Action<PowerUpType[]> onSelectionComplete)
        {
            Debug.Log($"[PowerUpSelectionUI] Configure() called. callback null={onSelectionComplete == null}");
            _onSelectionComplete = onSelectionComplete;
            _equippedItems = new PowerUpType[3];

            // Auto-find cauris text if not wired
            if (_caurisText == null)
            {
                foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (t.gameObject.name == "CaurisText") { _caurisText = t; break; }
            }

            // Auto-find equipped slot UI elements if not wired
            AutoFindEquippedSlots();

            RefreshAllSlots();
            RefreshEquippedBar();

            if (_powerUpSelectionHighlight != null) _powerUpSelectionHighlight.SetActive(false);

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
                    Debug.LogWarning("[PowerUpSelectionUI] All 3 slots full. Unequip something first.");
                RefreshAllSlots();
                return;
            }

            EquipToSlot(freeSlot, type);
            RefreshAllSlots();
        }

        private void OnContinueClicked()
        {
            // Collect all equipped power-ups into an array
            var result = new System.Collections.Generic.List<PowerUpType>();
            for (int i = 0; i < 3; i++)
            {
                if (_equippedItems[i] != PowerUpType.None)
                    result.Add(_equippedItems[i]);
            }

            Debug.Log($"[PowerUpSelectionUI] CONTINUE pressed. {result.Count} power-up(s) selected. callback null={_onSelectionComplete == null}");
            for (int i = 0; i < 3; i++)
                Debug.Log($"[PowerUpSelectionUI] Slot[{i}]: {_equippedItems[i]}");

            if (_onSelectionComplete != null)
            {
                _onSelectionComplete.Invoke(result.ToArray());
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

            _onSelectionComplete?.Invoke(System.Array.Empty<PowerUpType>());
            gameObject.SetActive(false);
        }

        #endregion

        #region Equip/Unequip Logic

        private int FindFreeSlot()
        {
            for (int i = 0; i < 3; i++)
                if (_equippedItems[i] == PowerUpType.None) return i;
            return -1;
        }

        private int FindEquippedPowerUp(PowerUpType type)
        {
            for (int i = 0; i < 3; i++)
                if (_equippedItems[i] == type) return i;
            return -1;
        }

        private bool IsEquipped(PowerUpType type) => FindEquippedPowerUp(type) >= 0;

        private void EquipToSlot(int slotIdx, PowerUpType type)
        {
            _equippedItems[slotIdx] = type;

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

            _equippedItems[slotIdx] = PowerUpType.None;
            RefreshEquippedBar();
            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSelectionUI] Unequipped {type} from slot {slotIdx}");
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
            if (_equippedSlotRoots != null && _equippedSlotRoots.Length == 3
                && _equippedSlotRoots[0] != null) return; // already wired

            _equippedSlotRoots = new GameObject[3];
            _equippedSlotIcons = new Image[3];
            _equippedSlotLabels = new TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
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
                var texts = go.GetComponentsInChildren<TextMeshProUGUI>(true);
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
            for (int i = 0; i < 3; i++)
            {
                if (_equippedSlotRoots == null || i >= _equippedSlotRoots.Length
                    || _equippedSlotRoots[i] == null) continue;

                var equipped = _equippedItems[i];

                if (equipped == PowerUpType.None)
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
                    Sprite icon = PowerUpTypeHelper.GetIcon(equipped);
                    string displayName = PowerUpTypeHelper.GetDisplayName(equipped);

                    if (_equippedSlotIcons != null && i < _equippedSlotIcons.Length && _equippedSlotIcons[i] != null)
                    {
                        _equippedSlotIcons[i].gameObject.SetActive(true);
                        _equippedSlotIcons[i].sprite = icon;
                    }
                    if (_equippedSlotLabels != null && i < _equippedSlotLabels.Length && _equippedSlotLabels[i] != null)
                    {
                        _equippedSlotLabels[i].text = displayName;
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

            RefreshPowerUpSlot(PowerUpType.EventailDeMamie, _eventailDeMamieLabel, _eventailDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.OeilDeMamie, _oeilDeMamieLabel, _oeilDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.CharbonArdent, _charbonArdentLabel, _charbonArdentButton);
            RefreshPowerUpSlot(PowerUpType.LoucheDeMamie, _loucheDeMamieLabel, _loucheDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.PilonDestructeur, _pilonDestructeurLabel, _pilonDestructeurButton);
            RefreshPowerUpSlot(PowerUpType.PimentAtomique, _pimentAtomiqueLabel, _pimentAtomiqueButton);
            RefreshPowerUpSlot(PowerUpType.CoupDePouceDeMamie, _coupDePouceDeMamieLabel, _coupDePouceDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.MaggiSecret, _maggiSecretLabel, _maggiSecretButton);
            RefreshPowerUpSlot(PowerUpType.CanariDeGrandMere, _canariDeGrandMereLabel, _canariDeGrandMereButton);
            RefreshPowerUpSlot(PowerUpType.MamieAdjoua, _mamieAdjouaLabel, _mamieAdjouaButton);
        }

        private void RefreshPowerUpSlot(PowerUpType type, TextMeshProUGUI label, Button button)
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

        #endregion
    }
}
