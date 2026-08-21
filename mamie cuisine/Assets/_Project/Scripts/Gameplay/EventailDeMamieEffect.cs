using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Eventail de Mamie power-up: pauses fire gauge decay for 5 seconds.
    /// Kitchen-only timed effect. 1 use per stage.
    /// </summary>
    public class EventailDeMamieEffect : IPowerUp
    {
        private int _remainingUses = 1;
        private bool _isActive;
        private float _timer;
        private FireGaugeManager _fireGauge;

        public PowerUpType PowerUpType => PowerUpType.EventailDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.EventailDeMamie);
        public PowerUpRarity Rarity => PowerUpRarity.Common;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => GameConstants.EVENTAIL_DURATION;
        public bool IsTimedEffect => true;
        public bool IsActive => _isActive;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[EventailDeMamieEffect] No remaining uses.");
                return false;
            }

            if (context.FireGauge == null)
            {
                Debug.LogWarning("[EventailDeMamieEffect] FireGauge is null, cannot activate.");
                return false;
            }

            _remainingUses--;
            _fireGauge = context.FireGauge;
            // Own pause token: the pause menu or a popup closing must not cancel
            // the paid Éventail freeze (and vice-versa).
            _fireGauge.PauseFire("EventailDeMamie");
            _timer = GameConstants.EVENTAIL_DURATION;
            _isActive = true;

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "EventailDeMamie",
                Position = Vector2Int.zero,
                AffectedPositions = System.Array.Empty<Vector2Int>(),
                IsMegaCombo = false
            });

            Debug.Log($"[EventailDeMamieEffect] Fire paused for {GameConstants.EVENTAIL_DURATION}s.");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime)
        {
            if (!_isActive) return;

            _timer -= deltaTime;
            if (_timer <= 0f)
            {
                Deactivate();
            }
        }

        public void Deactivate()
        {
            if (!_isActive) return;

            _isActive = false;
            _timer = 0f;

            if (_fireGauge != null)
            {
                _fireGauge.ResumeFire("EventailDeMamie");
                Debug.Log("[EventailDeMamieEffect] Fire resumed.");
            }

            _fireGauge = null;
        }

        public void OnStageEnd()
        {
            Deactivate();
            _remainingUses = 0;
        }
    }
}
