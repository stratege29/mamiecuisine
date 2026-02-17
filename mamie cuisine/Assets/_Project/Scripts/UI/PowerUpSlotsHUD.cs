using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD displaying up to 4 power-up slots at the bottom of the gameplay grid.
    /// Each slot shows an icon + badge with remaining uses (Candy Crush style).
    ///
    /// Slot assignment:
    ///   Slot 0 = equipped power-up (tappable if active)
    ///   Slot 1 = equipped legendary (display only)
    ///   Slots 2-3 = empty placeholders
    ///
    /// Setup in scene:
    /// - Anchor bottom-center, below the grid
    /// - HorizontalLayoutGroup with spacing 12, childAlignment MiddleCenter
    /// - 4 PowerUpSlotView children (64x64 each)
    ///
    /// Configured via SendMessage("ConfigureSlots", PowerUpSlotsConfig) from GameManagers.
    /// </summary>
    public class PowerUpSlotsHUD : MonoBehaviour
    {
        [Header("Slots")]
        [SerializeField] [Tooltip("4 slot views arranged horizontally")]
        private PowerUpSlotView[] _slots = new PowerUpSlotView[4];

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        /// <summary>
        /// Configures all 4 slots from a PowerUpSlotsConfig.
        /// Called via SendMessage from KitchenGameManager or MarketGameManager.
        /// </summary>
        public void ConfigureSlots(PowerUpSlotsConfig config)
        {
            if (config == null || config.Slots == null)
            {
                HideAll();
                return;
            }

            gameObject.SetActive(true);

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;

                SlotData data = (i < config.Slots.Length) ? config.Slots[i] : null;
                _slots[i].Configure(data);
            }

            if (_enableDebugLogs)
            {
                int filledCount = 0;
                for (int i = 0; i < config.Slots.Length; i++)
                {
                    if (config.Slots[i] != null) filledCount++;
                }
                Debug.Log($"[PowerUpSlotsHUD] Configured {filledCount} active slot(s)");
            }
        }

        /// <summary>
        /// Updates the remaining uses badge on a specific slot.
        /// Single-parameter overload for SendMessage compatibility.
        /// </summary>
        /// <param name="args">int array: [slotIndex, remainingUses]</param>
        public void UpdateSlotUses(int[] args)
        {
            if (args == null || args.Length < 2) return;
            UpdateSlotUses(args[0], args[1]);
        }

        /// <summary>
        /// Updates the remaining uses badge on a specific slot.
        /// </summary>
        /// <param name="slotIndex">Slot index (0-3).</param>
        /// <param name="remaining">Remaining uses.</param>
        public void UpdateSlotUses(int slotIndex, int remaining)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return;
            if (_slots[slotIndex] == null) return;

            _slots[slotIndex].UpdateUses(remaining);

            if (_enableDebugLogs)
                Debug.Log($"[PowerUpSlotsHUD] Slot {slotIndex} uses updated: {remaining}");
        }

        /// <summary>
        /// Highlights or un-highlights a specific slot (e.g. during targeting mode).
        /// </summary>
        public void SetSlotHighlight(int slotIndex, bool highlighted)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return;
            if (_slots[slotIndex] == null) return;

            _slots[slotIndex].SetHighlight(highlighted);
        }

        /// <summary>
        /// Hides all slots and the entire HUD.
        /// Called when the stage ends.
        /// </summary>
        public void HideAll()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                    _slots[i].Configure(null);
            }

            if (_enableDebugLogs)
                Debug.Log("[PowerUpSlotsHUD] All slots hidden");
        }
    }
}
