using System.Collections;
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
    /// In addition to the main burst at the origin, a MatchBurst is played at each
    /// affected position with a 30 ms stagger, creating a beam-sweep effect across
    /// the full row or column.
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

            var originWorld = GridPositionToWorld(evt.Position);
            var rotation = DetermineRotation(evt.AffectedPositions);

            // Play main burst at origin.
            VFXPoolManager.Instance.Play(VFXType.ElanLine, originWorld, rotation);

            // Sweep: play MatchBurst at each affected position with stagger.
            if (evt.AffectedPositions != null)
            {
                StartCoroutine(PlayLineSweep(evt.AffectedPositions, evt.Position));
            }
        }

        /// <summary>
        /// Plays a MatchBurst at each affected position sorted by distance from the
        /// origin, giving the impression of a beam sweeping outward.
        /// </summary>
        private IEnumerator PlayLineSweep(Vector2Int[] positions, Vector2Int origin)
        {
            // Copy to avoid mutating the event data.
            var sorted = (Vector2Int[])positions.Clone();

            System.Array.Sort(sorted, (a, b) =>
            {
                float distA = Vector2Int.Distance(a, origin);
                float distB = Vector2Int.Distance(b, origin);
                return distA.CompareTo(distB);
            });

            float stagger = 0.03f; // 30 ms between each tile
            foreach (var pos in sorted)
            {
                var worldPos = GridPositionToWorld(pos);
                VFXPoolManager.Instance.Play(VFXType.MatchBurst, worldPos);
                yield return new WaitForSeconds(stagger);
            }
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
