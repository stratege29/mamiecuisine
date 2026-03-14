using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to MatchDetectedEvent and plays CascadeSparkle VFX only when
    /// the event is part of a cascade chain (IsCascade == true).
    ///
    /// Cascade depth scales the effect: depth 1-2 play once, depth 3+ play
    /// additional instances at tile positions to visually reinforce the chain.
    /// This stays within the VFX budget (VFXPoolManager.Play handles pool limits).
    ///
    /// Attach to a persistent gameplay GameObject in the kitchen scene.
    /// </summary>
    public class CascadeSparkleVFX : MonoBehaviour
    {
        [Header("Sparkle Settings")]
        [Tooltip("Cascade depth threshold above which extra sparkles are spawned per tile.")]
        [SerializeField] private int _deepCascadeThreshold = 3;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
        }

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (!evt.IsCascade)
                return;

            if (evt.MatchedPositions == null || evt.MatchedPositions.Length == 0)
                return;

            // Always play one sparkle at the center of the match.
            var centerPos = CalculateCenterWorld(evt.MatchedPositions);
            VFXPoolManager.Instance.Play(VFXType.CascadeSparkle, centerPos);

            // For deep cascades, also play a sparkle at each individual tile
            // to reinforce the chain visually. VFXPoolManager pools will clamp
            // excess requests gracefully when exhausted.
            if (evt.CascadeDepth >= _deepCascadeThreshold)
            {
                for (int i = 0; i < evt.MatchedPositions.Length; i++)
                {
                    var tilePos = GridPositionToWorld(evt.MatchedPositions[i]);
                    if (tilePos != centerPos)
                        VFXPoolManager.Instance.Play(VFXType.CascadeSparkle, tilePos);
                }
            }
        }

        private static Vector3 CalculateCenterWorld(Vector2Int[] positions)
        {
            float sumX = 0f;
            float sumY = 0f;
            for (int i = 0; i < positions.Length; i++)
            {
                sumX += positions[i].x;
                sumY += positions[i].y;
            }
            return new Vector3((sumX / positions.Length) * 0.85f,
                               (sumY / positions.Length) * 0.85f,
                               0f);
        }

        private static Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * 0.85f, gridPos.y * 0.85f, 0f);
        }
    }
}
