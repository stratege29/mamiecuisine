using System.Collections;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Routes match quality, cascade, and dish production events to FloatingTextManager
    /// with rich Ivorian-flavored vocabulary and VFX triggers.
    ///
    /// Match quality tiers (with random phrase rotation):
    ///   Match3  → "Bien!", "Ça va!", "Okay!"
    ///   Match4  → "Super!", "Wôtô!", "Tchè!"
    ///   Match5  → "Excellent!", "Magie!", "C'est chaud!"
    ///   MatchL  → "Magnifique!", "Yako yako!", "On est dedans!"
    ///
    /// Cascade tiers:
    ///   3-4     → "COMBO x{n}!", "Ça chaffe!", "On gère!"
    ///   5+      → "DJAKOUADJO!!", "GBAGBA!!"
    ///
    /// Dish produced:
    ///   Normal  → "C'est prêt!", "Dêh!", "Un de plus!"
    ///   Last    → "PLAT TERMINÉ!!", "C'EST BOUILLI!!"
    ///
    /// Triggers existing VFX (ScreenFlash, ScreenShake, BorderGlow) on higher tiers.
    /// </summary>
    public class MatchQualityTextController : MonoBehaviour
    {
        // Colors driven by GameUIColors (centralized palette)

        // -----------------------------------------------------------------
        // Text pools — random rotation for variety
        // -----------------------------------------------------------------

        private static readonly string[] Match3Texts = { "Bien!", "Ça va!", "Okay!", "Pas mal!" };
        private static readonly string[] Match4Texts = { "Super!", "Wôtô!", "Tchè!", "Ça donne!" };
        private static readonly string[] Match5Texts = { "Excellent!", "Magie!", "C'est chaud!", "Waouh!" };
        private static readonly string[] MatchLTexts = { "Magnifique!", "Yako yako!", "On est dedans!", "Gbê!" };

        private static readonly string[] Combo3Texts = { "COMBO x{0}!", "Ça chaffe!", "On gère!" };
        private static readonly string[] Combo5Texts = { "DJAKOUADJO!!", "GBAGBA!!", "C'EST GÂTÉ!!" };

        private static readonly string[] DishTexts     = { "C'est prêt!", "Dêh!", "Un de plus!", "Garba chaud!" };
        private static readonly string[] DishLastTexts  = { "PLAT TERMINÉ!!", "C'EST BOUILLI!!", "ON A GAGNÉ!!" };

        // -----------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        // -----------------------------------------------------------------
        // Match quality
        // -----------------------------------------------------------------

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (evt.IsCascade) return;

            string label;
            Color color;
            float scale;

            switch (evt.MatchType)
            {
                case "Match4":
                    label = Pick(Match4Texts);
                    color = GameUIColors.Yellow;
                    scale = 1.2f;
                    // Small flash for good matches
                    GameEvents.Publish(new GameEvents.ScreenFlashEvent
                    {
                        FlashColor = GameUIColors.Yellow, Alpha = 0.1f, Duration = 0.1f
                    });
                    break;

                case "Match5":
                    label = Pick(Match5Texts);
                    color = GameUIColors.Orange;
                    scale = 1.5f;
                    // Flash + subtle shake
                    GameEvents.Publish(new GameEvents.ScreenFlashEvent
                    {
                        FlashColor = GameUIColors.Orange, Alpha = 0.15f, Duration = 0.12f
                    });
                    GameEvents.Publish(new GameEvents.ScreenShakeEvent
                    {
                        Intensity = 0.04f, Duration = 0.15f
                    });
                    break;

                case "MatchL":
                    label = Pick(MatchLTexts);
                    color = GameUIColors.Orange;
                    scale = 1.3f;
                    GameEvents.Publish(new GameEvents.ScreenFlashEvent
                    {
                        FlashColor = GameUIColors.Orange, Alpha = 0.12f, Duration = 0.1f
                    });
                    break;

                default: // Match3
                    label = Pick(Match3Texts);
                    color = GameUIColors.White;
                    scale = 1.0f;
                    break;
            }

            Vector3 spawnPos = evt.WorldCenter != Vector3.zero
                ? evt.WorldCenter
                : CalculateCentroid(evt.MatchedPositions);

            FloatingTextManager.Instance?.ShowText(label, spawnPos, color, scale);
        }

        // -----------------------------------------------------------------
        // Cascade combos
        // -----------------------------------------------------------------

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                string text = Pick(Combo5Texts);
                FloatingTextManager.Instance?.ShowText(
                    text,
                    new Vector3(0f, 2f, 0f),
                    GameUIColors.Red,
                    2.2f
                );
                // Border glow on then auto-off after 1s
                GameEvents.Publish(new GameEvents.BorderGlowEvent
                {
                    CascadeDepth = evt.CascadeDepth
                });
                StartCoroutine(EndBorderGlowDelayed(1f));
            }
            else if (evt.CascadeDepth >= 3)
            {
                string template = Pick(Combo3Texts);
                string text = template.Contains("{0}")
                    ? string.Format(template, evt.CascadeDepth)
                    : template;

                FloatingTextManager.Instance?.ShowText(
                    text,
                    new Vector3(0f, 1.5f, 0f),
                    GameUIColors.Purple,
                    1.5f
                );
            }
        }

        // -----------------------------------------------------------------
        // Dish production
        // -----------------------------------------------------------------

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            bool isLast = evt.TotalProduced >= evt.TargetCount;
            string text;
            Color color;
            float scale;

            if (isLast)
            {
                text = Pick(DishLastTexts);
                color = GameUIColors.Gold;
                scale = 2.0f;
            }
            else
            {
                text = Pick(DishTexts);
                color = GameUIColors.Green;
                scale = 1.3f;
            }

            FloatingTextManager.Instance?.ShowText(
                text,
                new Vector3(0f, 1f, 0f),
                color,
                scale
            );
        }

        // -----------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------

        private static string Pick(string[] pool)
        {
            return pool[Random.Range(0, pool.Length)];
        }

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

            const float GridToWorld = 0.85f;
            return new Vector3(avgX * GridToWorld, avgY * GridToWorld, 0f);
        }

        private IEnumerator EndBorderGlowDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            GameEvents.Publish(new GameEvents.BorderGlowEvent { IsEnded = true });
        }
    }
}
