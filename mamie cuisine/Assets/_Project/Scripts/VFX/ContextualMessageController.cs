using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Listens for game-state events and shows contextual floating text feedback
    /// via FloatingTextManager. Handles move-count pressure, dish target achievement,
    /// and fire-gauge peak warnings.
    ///
    /// Attach this MonoBehaviour to any persistent gameplay GameObject alongside
    /// MatchQualityTextController. It is self-contained and does not modify gameplay.
    ///
    /// A spam-prevention cooldown (default 5 s) ensures messages do not overlap
    /// when multiple events fire in rapid succession (e.g., cascade producing a dish
    /// while the fire gauge also peaks).
    ///
    /// Triggers:
    ///   MoveCountChangedEvent  - "Dernier coup!"  when 1 move remains
    ///   DishProducedEvent      - "Objectif atteint!" when target is reached
    ///   FireGaugeChangedEvent  - "Feu maximum!"   when gauge >= 95 % of max
    /// </summary>
    public class ContextualMessageController : MonoBehaviour
    {
        // -----------------------------------------------------------------
        // Inspector fields
        // -----------------------------------------------------------------

        [Header("Spam Prevention")]
        [SerializeField] private float _messageCooldown = 5f;

        // -----------------------------------------------------------------
        // Static color palette
        // -----------------------------------------------------------------

        private static readonly Color ColorRed       = new Color(1f, 0.15f, 0.1f);
        private static readonly Color ColorGold      = new Color(1f, 0.85f, 0.2f);
        private static readonly Color ColorOrangeRed = new Color(1f, 0.4f, 0.1f);

        // -----------------------------------------------------------------
        // Private state
        // -----------------------------------------------------------------

        private float _lastMessageTime = -999f;

        // -----------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        // -----------------------------------------------------------------
        // Event handlers
        // -----------------------------------------------------------------

        private void OnMoveCountChanged(GameEvents.MoveCountChangedEvent evt)
        {
            // MoveCountChangedEvent in GameEvents uses RemainingMoves / TotalMoves
            if (evt.RemainingMoves != 1) return;

            // Last-move pressure is always urgent; bypass the spam cooldown.
            ShowMessage("Dernier coup!", new Vector3(0f, 2f, 0f), ColorRed, 1.5f, bypassCooldown: true);
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            if (evt.TotalProduced < evt.TargetCount) return;

            ShowMessage("Objectif atteint!", new Vector3(0f, 2f, 0f), ColorGold, 1.5f);
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            // Guard: MaxValue must be positive to avoid divide-by-zero
            if (evt.MaxValue <= 0f) return;

            if (evt.CurrentValue < evt.MaxValue * 0.95f) return;

            ShowMessage("Feu maximum!", new Vector3(0f, 2f, 0f), ColorOrangeRed, 1.3f);
        }

        // -----------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------

        private void ShowMessage(
            string text,
            Vector3 worldPos,
            Color color,
            float scale,
            bool bypassCooldown = false)
        {
            float now = Time.time;

            if (!bypassCooldown && now - _lastMessageTime < _messageCooldown)
                return;

            _lastMessageTime = now;
            FloatingTextManager.Instance?.ShowText(text, worldPos, color, scale);
        }
    }
}
