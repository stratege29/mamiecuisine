using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Configuration data for the 3 power-up slots HUD displayed at the bottom of the grid.
    /// Lives in Gameplay namespace so GameManagers can create it and pass via SendMessage
    /// to the UI assembly (which references Gameplay).
    /// </summary>
    public class PowerUpSlotsConfig
    {
        /// <summary>
        /// Array of up to 3 slot configurations. Null entries = empty slots.
        /// </summary>
        public SlotData[] Slots;
    }

    /// <summary>
    /// Data for a single power-up slot in the HUD.
    /// </summary>
    public class SlotData
    {
        /// <summary>Display name of the power-up.</summary>
        public string Name;

        /// <summary>Icon sprite for the slot. Null = empty/placeholder.</summary>
        public Sprite Icon;

        /// <summary>
        /// Maximum uses for this slot.
        /// Positive = active power-up with uses count.
        /// 0 = passive power-up or legendary (no badge shown).
        /// </summary>
        public int MaxUses;

        /// <summary>Whether this slot is tappable (active power-ups only).</summary>
        public bool IsActive;

        /// <summary>Callback invoked when the slot is tapped. Null for non-interactive slots.</summary>
        public System.Action OnTap;

        /// <summary>Short description of effect shown on tap (e.g. "+5 moves applique!").</summary>
        public string EffectDescription;

        /// <summary>
        /// Callback invoked when an empty slot is tapped (for mid-game power-up purchase).
        /// Only used when Icon is null and this callback is set.
        /// </summary>
        public System.Action<int> OnEmptySlotTap;

        /// <summary>Background color for this slot (distinct per power-up type).</summary>
        public Color BackgroundColor;
    }

    /// <summary>
    /// Arguments for MidGamePowerUpPopupUI.Show() via SendMessage (single-parameter constraint).
    /// </summary>
    public class MidGamePopupArgs
    {
        public string StageType;
        public int SlotIndex;
        public System.Action<Data.PowerUpType, int> OnPurchased;
        public System.Action OnClosed;

        public MidGamePopupArgs(string stageType, int slotIndex,
            System.Action<Data.PowerUpType, int> onPurchased, System.Action onClosed)
        {
            StageType = stageType;
            SlotIndex = slotIndex;
            OnPurchased = onPurchased;
            OnClosed = onClosed;
        }
    }
}
