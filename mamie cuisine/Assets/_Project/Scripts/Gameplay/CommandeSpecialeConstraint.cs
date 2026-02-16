using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Commande speciale" constraint.
    /// Limits the player to a fixed number of moves and disables the fire gauge.
    /// The player must complete the dish target within the move limit.
    ///
    /// Apply: Sets the move limit on the context and stops the fire gauge.
    /// Validate: Checks if MovesUsed exceeds MoveLimit. Publishes MoveCountChangedEvent
    ///           so the UI can display remaining moves.
    /// </summary>
    public class CommandeSpecialeConstraint : IMamieConstraint
    {
        private int _lastPublishedMovesUsed;

        public MamieConstraintType ConstraintType => MamieConstraintType.CommandeSpeciale;

        public string DisplayName => "Commande speciale";

        public void Apply(MamieChallengeContext context)
        {
            // Set move limit from context (populated from SO_LevelConfig.mamieMoveLimit),
            // falling back to the default constant
            if (context.MoveLimit <= 0)
            {
                context.MoveLimit = GameConstants.MAMIE_COMMANDE_SPECIALE_MOVES;
            }

            // Disable fire gauge: in Commande Speciale, there is no time pressure,
            // only a move limit
            if (context.FireGauge != null)
            {
                context.FireGauge.StopFire();
            }

            // Reset tracking
            _lastPublishedMovesUsed = -1;

            // Publish initial move count
            PublishMoveCount(context);

            Debug.Log($"[CommandeSpecialeConstraint] Move limit set to {context.MoveLimit}. Fire gauge disabled.");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            // Publish move count change if it has changed since last check
            if (context.MovesUsed != _lastPublishedMovesUsed)
            {
                PublishMoveCount(context);
            }

            // Fail if player has exceeded the move limit
            if (context.MovesUsed >= context.MoveLimit)
            {
                Debug.Log($"[CommandeSpecialeConstraint] Move limit reached: {context.MovesUsed}/{context.MoveLimit}. Challenge failed.");
                return false;
            }

            return true;
        }

        public void OnChallengeEnd()
        {
            _lastPublishedMovesUsed = -1;
        }

        /// <summary>
        /// Publishes the MoveCountChangedEvent so the UI can update the move counter display.
        /// </summary>
        private void PublishMoveCount(MamieChallengeContext context)
        {
            _lastPublishedMovesUsed = context.MovesUsed;

            int remaining = Mathf.Max(0, context.MoveLimit - context.MovesUsed);

            GameEvents.Publish(new GameEvents.MoveCountChangedEvent
            {
                RemainingMoves = remaining,
                TotalMoves = context.MoveLimit
            });
        }
    }
}
