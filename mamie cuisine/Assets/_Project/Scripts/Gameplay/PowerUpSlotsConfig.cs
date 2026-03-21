using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Configuration data for the 4 power-up slots HUD displayed at the bottom of the grid.
    /// Lives in Gameplay namespace so GameManagers can create it and pass via SendMessage
    /// to the UI assembly (which references Gameplay).
    /// </summary>
    public class PowerUpSlotsConfig
    {
        /// <summary>
        /// Array of up to 4 slot configurations. Null entries = empty slots.
        /// </summary>
        public SlotData[] Slots;
    }

    /// <summary>
    /// Data for a single power-up slot in the HUD.
    /// </summary>
    public class SlotData
    {
        /// <summary>Display name of the power-up/legendary.</summary>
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
    }
}
