using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    public class CanariDeGrandMereEffect : IPowerUp
    {
        private int _remainingUses = 1;
        private bool _isActive;
        private int _matchesRemaining;
        private PowerUpContext _context;
        private Action<GameEvents.MatchDetectedEvent> _matchHandler;

        public PowerUpType PowerUpType => PowerUpType.CanariDeGrandMere;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.CanariDeGrandMere);
        public PowerUpRarity Rarity => PowerUpRarity.Epic;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => _isActive;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[CanariDeGrandMere] No remaining uses.");
                return false;
            }

            if (_isActive)
            {
                Debug.Log("[CanariDeGrandMere] Already active.");
                return false;
            }

            if (context.DishTracker == null)
            {
                Debug.LogWarning("[CanariDeGrandMere] DishTracker is null.");
                return false;
            }

            _context = context;
            _remainingUses--;
            _isActive = true;
            _matchesRemaining = GameConstants.CANARI_DOUBLE_MATCH_COUNT;

            context.DishTracker.AddMultiplier("canari", 2);

            _matchHandler = OnMatchCompleted;
            GameEvents.Subscribe(_matchHandler);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "CanariDeGrandMere",
                Position = Vector2Int.zero,
                AffectedPositions = System.Array.Empty<Vector2Int>(),
                IsMegaCombo = false
            });

            Debug.Log($"[CanariDeGrandMere] Activated. Next {_matchesRemaining} matches count double.");
            return true;
        }

        private void OnMatchCompleted(GameEvents.MatchDetectedEvent evt)
        {
            if (!_isActive) return;

            _matchesRemaining--;
            Debug.Log($"[CanariDeGrandMere] Match counted. Remaining: {_matchesRemaining}");

            if (_matchesRemaining <= 0)
            {
                Deactivate();
            }
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime) { }

        public void Deactivate()
        {
            if (!_isActive) return;
            _isActive = false;

            if (_context?.DishTracker != null)
            {
                _context.DishTracker.RemoveMultiplier("canari");
            }

            if (_matchHandler != null)
            {
                GameEvents.Unsubscribe(_matchHandler);
                _matchHandler = null;
            }

            Debug.Log("[CanariDeGrandMere] Deactivated. Multiplier removed.");
        }

        public void OnStageEnd()
        {
            Deactivate();
            _remainingUses = 0;
        }
    }
}
