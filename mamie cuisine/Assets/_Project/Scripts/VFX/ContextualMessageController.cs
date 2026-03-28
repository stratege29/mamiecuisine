using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Shows contextual floating text for game-state events with Ivorian flavor.
    ///
    /// Triggers:
    ///   MoveCountChangedEvent  → "Dernier coup!", "Faut gérer!", "Attention dêh!"
    ///   FireGaugeChangedEvent  → "Feu maximum!", "C'est brûlant!", "On cuit bien!"
    ///
    /// Note: DishProduced feedback is now handled by MatchQualityTextController.
    /// </summary>
    public class ContextualMessageController : MonoBehaviour
    {
        [Header("Spam Prevention")]
        [SerializeField] private float _messageCooldown = 5f;

        // Colors driven by GameUIColors (centralized palette)

        private static readonly string[] LastMoveTexts = { "Dernier coup!", "Faut gérer!", "Attention dêh!" };
        private static readonly string[] FireMaxTexts  = { "Feu maximum!", "C'est brûlant!", "On cuit bien!" };

        private float _lastMessageTime = -999f;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        private void OnMoveCountChanged(GameEvents.MoveCountChangedEvent evt)
        {
            if (evt.RemainingMoves != 1) return;
            ShowMessage(Pick(LastMoveTexts), new Vector3(0f, 2f, 0f), GameUIColors.Red, 1.5f, bypassCooldown: true);

            GameEvents.Publish(new GameEvents.ScreenShakeEvent
            {
                Intensity = 0.05f, Duration = 0.2f
            });
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            if (evt.MaxValue <= 0f) return;
            if (evt.CurrentValue < evt.MaxValue * 0.95f) return;
            ShowMessage(Pick(FireMaxTexts), new Vector3(0f, 2f, 0f), GameUIColors.OrangeRed, 1.3f);
        }

        private void ShowMessage(string text, Vector3 worldPos, Color color, float scale, bool bypassCooldown = false)
        {
            float now = Time.time;
            if (!bypassCooldown && now - _lastMessageTime < _messageCooldown) return;
            _lastMessageTime = now;
            FloatingTextManager.Instance?.ShowText(text, worldPos, color, scale);
        }

        private static string Pick(string[] pool) => pool[Random.Range(0, pool.Length)];
    }
}
