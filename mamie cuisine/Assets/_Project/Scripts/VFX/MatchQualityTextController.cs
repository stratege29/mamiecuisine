using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Listens for match and cascade combo events and routes quality feedback
    /// text to FloatingTextManager.
    ///
    /// Attach this MonoBehaviour to any persistent gameplay GameObject
    /// (e.g., the VFX Controller root that survives scene transitions).
    ///
    /// Player-initiated matches show quality labels ("Bien!", "Super!", etc.)
    /// at the centroid of matched tiles. Cascade combos show callouts at fixed
    /// screen-center positions so they never overlap grid content.
    ///
    /// Match quality tiers:
    ///   Match3  -> "Bien!"       white,    scale 1.0
    ///   Match4  -> "Super!"      yellow,   scale 1.2
    ///   Match5  -> "Excellent!"  orange,   scale 1.5
    ///   MatchL  -> "Magnifique!" orange,   scale 1.3
    ///
    /// Cascade tiers:
    ///   depth >= 3              -> "Combo x{n}!"  purple,   scale 1.5
    ///   IsMegaCombo (depth 5+)  -> "DJAKOUADJO!"  red,      scale 2.0
    /// </summary>
    public class MatchQualityTextController : MonoBehaviour
    {
        // -----------------------------------------------------------------
        // Static color palette
        // -----------------------------------------------------------------

        private static readonly Color ColorWhite      = Color.white;
        private static readonly Color ColorYellow     = new Color(1f, 0.9f, 0.2f);
        private static readonly Color ColorOrange     = new Color(1f, 0.6f, 0.1f);
        private static readonly Color ColorRed        = new Color(1f, 0.15f, 0.1f);
        private static readonly Color ColorPurple     = new Color(0.8f, 0.3f, 1f);

        // -----------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
        }

        // -----------------------------------------------------------------
        // Event handlers
        // -----------------------------------------------------------------

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            // Cascade matches produce their own combo callout via OnCascadeCombo;
            // skip quality labels for automated cascade steps.
            if (evt.IsCascade) return;

            string label;
            Color color;
            float scale;

            switch (evt.MatchType)
            {
                case "Match4":
                    label = "Super!";
                    color = ColorYellow;
                    scale = 1.2f;
                    break;

                case "Match5":
                    label = "Excellent!";
                    color = ColorOrange;
                    scale = 1.5f;
                    break;

                case "MatchL":
                    label = "Magnifique!";
                    color = ColorOrange;
                    scale = 1.3f;
                    break;

                default: // "Match3" and any unrecognised type
                    label = "Bien!";
                    color = ColorWhite;
                    scale = 1.0f;
                    break;
            }

            Vector3 spawnPos = evt.WorldCenter != Vector3.zero ? evt.WorldCenter : CalculateCentroid(evt.MatchedPositions);
            FloatingTextManager.Instance?.ShowText(label, spawnPos, color, scale);
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                FloatingTextManager.Instance?.ShowText(
                    "DJAKOUADJO!",
                    new Vector3(0f, 2f, 0f),
                    ColorRed,
                    2.0f
                );
            }
            else if (evt.CascadeDepth >= 3)
            {
                FloatingTextManager.Instance?.ShowText(
                    $"Combo x{evt.CascadeDepth}!",
                    new Vector3(0f, 1.5f, 0f),
                    ColorPurple,
                    1.5f
                );
            }
        }

        // -----------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------

        /// <summary>
        /// Converts grid positions (row, col stored as Vector2Int) to an averaged
        /// world position. The 0.85 factor maps grid indices to world units assuming
        /// typical tile spacing; adjust if your GridView uses a different cell size.
        /// </summary>
        private static Vector3 CalculateCentroid(Vector2Int[] positions)
        {
            if (positions == null || positions.Length == 0)
                return Vector3.zero;

            float sumX = 0f;
            float sumY = 0f;

            for (int i = 0; i < positions.Length; i++)
            {
                sumX += positions[i].x;
                sumY += positions[i].y;
            }

            float avgX = sumX / positions.Length;
            float avgY = sumY / positions.Length;

            // Scale from grid index space to world space
            const float GridToWorld = 0.85f;
            return new Vector3(avgX * GridToWorld, avgY * GridToWorld, 0f);
        }
    }
}
