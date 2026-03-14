using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to PowerUpActivatedEvent and plays the ElanLine VFX when
    /// PowerUpType == "Elan".
    ///
    /// Orientation detection: if all AffectedPositions share the same row (Y),
    /// the line is horizontal (default rotation). If they share the same column (X),
    /// the particle system is rotated 90 degrees on the Z-axis to represent
    /// a vertical sweep.
    ///
    /// Attach to a persistent gameplay GameObject in the kitchen/market scene.
    /// </summary>
    public class ElanLineVFX : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.PowerUpType != GameConstants.ELAN_LINE_CLEAR)
                return;

            var worldPos = GridPositionToWorld(evt.Position);
            var rotation = DetermineRotation(evt.AffectedPositions);

            VFXPoolManager.Instance.Play(VFXType.ElanLine, worldPos, rotation);
        }

        /// <summary>
        /// Returns identity rotation for horizontal lines, or a 90-degree Z rotation
        /// for vertical lines. Falls back to identity when orientation is ambiguous.
        /// </summary>
        private static Quaternion DetermineRotation(Vector2Int[] affectedPositions)
        {
            if (affectedPositions == null || affectedPositions.Length < 2)
                return Quaternion.identity;

            bool allSameRow = true;
            bool allSameCol = true;

            int firstRow = affectedPositions[0].y;
            int firstCol = affectedPositions[0].x;

            for (int i = 1; i < affectedPositions.Length; i++)
            {
                if (affectedPositions[i].y != firstRow)
                    allSameRow = false;
                if (affectedPositions[i].x != firstCol)
                    allSameCol = false;
            }

            if (allSameCol)
                return Quaternion.Euler(0f, 0f, 90f);

            // Horizontal is the default particle system orientation.
            return Quaternion.identity;
        }

        private static Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * 0.85f, gridPos.y * 0.85f, 0f);
        }
    }
}
