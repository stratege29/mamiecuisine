using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to MatchDetectedEvent and plays a MatchBurst particle at the
    /// world-space center of the match (provided by the event publisher).
    /// Attach to a persistent gameplay GameObject in the kitchen/market scene.
    /// </summary>
    public class MatchBurstVFX : MonoBehaviour
    {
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
            Debug.Log($"[MatchBurstVFX] OnMatchDetected fired! MatchType={evt.MatchType}, WorldCenter={evt.WorldCenter}");

            if (evt.WorldCenter == Vector3.zero && (evt.MatchedPositions == null || evt.MatchedPositions.Length == 0))
            {
                Debug.LogWarning("[MatchBurstVFX] No WorldCenter and no MatchedPositions — skipping VFX.");
                return;
            }

            if (!VFXPoolManager.HasInstance)
            {
                Debug.LogError("[MatchBurstVFX] VFXPoolManager.Instance is null! Is VFXPoolManager in the scene?");
                return;
            }

            // Use WorldCenter from event (accurate, computed by GridView)
            Vector3 spawnPos = evt.WorldCenter;
            Debug.Log($"[MatchBurstVFX] Playing MatchBurst at world pos {spawnPos}");
            var ps = VFXPoolManager.Instance.Play(VFXType.MatchBurst, spawnPos);
            Debug.Log($"[MatchBurstVFX] Play returned: {(ps != null ? ps.name : "NULL")} | isPlaying={ps?.isPlaying}");
        }
    }
}
