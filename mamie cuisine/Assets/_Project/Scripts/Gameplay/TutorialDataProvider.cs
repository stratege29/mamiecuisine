using System.Collections.Generic;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Provides pre-configured tutorial steps for levels 1-3.
    /// These can be used to populate SO_LevelConfig.tutorialSteps via an Editor tool
    /// or called at runtime as a fallback when SO data is empty.
    ///
    /// Progression:
    ///   Level 1 (Alloco)           — Full hand-holding: swipe guide, match concept, simplified grid
    ///   Level 2 (Attieke Poisson)  — Introduce fillers + specials, less guidance
    ///   Level 3 (Garba)            — Minimal tips, player is autonomous
    /// </summary>
    public static class TutorialDataProvider
    {
        /// <summary>
        /// Returns tutorial steps for the given level number (1-3).
        /// Returns an empty list for levels without tutorial data.
        /// </summary>
        public static List<TutorialStep> GetStepsForLevel(int levelNumber)
        {
            return levelNumber switch
            {
                1 => GetLevel1Steps(),
                2 => GetLevel2Steps(),
                3 => GetLevel3Steps(),
                _ => new List<TutorialStep>()
            };
        }

        /// <summary>
        /// Level 1 - Alloco: Full guided tutorial.
        /// Market: explain swipe, show how to buy ingredients, guided match.
        /// Kitchen: explain the "3 different" concept, slow fire, spotlight on grid.
        /// </summary>
        private static List<TutorialStep> GetLevel1Steps()
        {
            return new List<TutorialStep>
            {
                // === MARKET PHASE ===

                // Step 0: Welcome — tap to continue (no block, just overlay)
                new TutorialStep
                {
                    message = "Bienvenue mon petit ! Ici c'est le marché de Mamie.",
                    phase = "Market",
                    requiredAction = TutorialActionType.None,
                    textPosition = TutorialTextPosition.Center,
                    showPointer = false,
                    autoAdvance = false
                },

                // Step 1: Explain swipe — tap to continue, spotlight on grid (no block!)
                new TutorialStep
                {
                    message = "Glisse ton doigt pour échanger deux ingrédients. Aligne 3 pareils pour les acheter !",
                    phase = "Market",
                    requiredAction = TutorialActionType.None,
                    targetId = "MarketGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = false,
                    autoAdvance = false
                },

                // Step 2: Player must perform a match — block input outside grid
                new TutorialStep
                {
                    message = "À toi ! Fais glisser un ingrédient pour créer un alignement.",
                    phase = "Market",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "MarketGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true,
                    keepPausedDuringAction = false
                },

                // Step 3: Congrats — spotlight on basket, auto-advance
                new TutorialStep
                {
                    message = "Bravo ! Tes ingrédients vont dans le panier en haut. Remplis-le pour passer en cuisine !",
                    phase = "Market",
                    requiredAction = TutorialActionType.None,
                    targetId = "Basket",
                    textPosition = TutorialTextPosition.Bottom,
                    showPointer = true,
                    autoAdvance = true,
                    autoAdvanceDelay = 4f
                },

                // === KITCHEN PHASE ===
                new TutorialStep
                {
                    message = "Maintenant on cuisine ! Ici, aligne 3 ingrédients DIFFÉRENTS pour préparer un plat.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    textPosition = TutorialTextPosition.Top,
                    showPointer = false,
                    autoAdvance = false
                },
                new TutorialStep
                {
                    message = "Attention : c'est pas comme au marché ! Il faut 3 ingrédients différents, pas pareils !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "KitchenGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true
                },
                new TutorialStep
                {
                    message = "Allez, prépare ton premier plat ! Fais un match de 3 ingrédients différents.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "KitchenGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true
                },
                new TutorialStep
                {
                    message = "Eh heh ! Tu vois le feu en bas ? S'il s'éteint, c'est fini ! Continue à cuisiner pour le garder allumé.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "FireGauge",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    autoAdvance = true,
                    autoAdvanceDelay = 4f
                }
            };
        }

        /// <summary>
        /// Level 2 - Attieke Poisson: Introduce fillers and specials.
        /// Market: brief reminder, then free play.
        /// Kitchen: explain fillers (Charbon, Maggi), explain how specials clear them.
        /// </summary>
        private static List<TutorialStep> GetLevel2Steps()
        {
            return new List<TutorialStep>
            {
                // === MARKET PHASE ===
                new TutorialStep
                {
                    message = "Tu connais déjà le marché ! Achète tes ingrédients. Aujourd'hui c'est Attiéké Poisson !",
                    phase = "Market",
                    requiredAction = TutorialActionType.None,
                    textPosition = TutorialTextPosition.Top,
                    showPointer = false,
                    autoAdvance = true,
                    autoAdvanceDelay = 3f
                },

                // === KITCHEN PHASE ===
                new TutorialStep
                {
                    message = "Eh mon petit, regarde bien ma cuisine. Tu vois ces objets entre tes ingrédients ? Ce sont mes AIDES CUISINE. Elles vont t'aider à gagner gros.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "KitchenGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = false
                },
                new TutorialStep
                {
                    message = "Pour activer une aide cuisine, c'est simple : aligne 3 AIDES IDENTIQUES, comme tu fais avec les ingrédients au marché. 3 charbons ensemble, 3 maggis ensemble, etc.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "KitchenGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = false
                },

                // === CHARBON ===
                new TutorialStep
                {
                    message = "Ça, c'est mon CHARBON. Aligne 3 charbons ensemble : ton feu se RALLUME d'un coup ! Garde-le pour quand ta jauge est presque vide.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "Filler_Charbon",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true
                },
                new TutorialStep
                {
                    message = "Allez, essaie ! Aligne 3 charbons pour rallumer le feu.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "Filler_Charbon",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true,
                    keepPausedDuringAction = true
                },

                // === MAGGI ===
                new TutorialStep
                {
                    message = "Ça, c'est mon MAGGI. Aligne 3 cubes maggi : ton PROCHAIN plat va te rapporter DEUX FOIS plus de points. Bon pour les gros scores !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "Filler_Maggi",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    resetGridBefore = true
                },
                new TutorialStep
                {
                    message = "À toi ! Aligne 3 cubes maggi.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "Filler_Maggi",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true,
                    keepPausedDuringAction = true
                },

                // === EAU ===
                new TutorialStep
                {
                    message = "Ça, c'est mon EAU. Aligne 3 sachets d'eau : ça nettoie TOUTES les aides cuisine autour. Tes ingrédients ne bougent pas, eux sont protégés.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "Filler_Eau",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    resetGridBefore = true
                },
                new TutorialStep
                {
                    message = "Vas-y ! Aligne 3 sachets d'eau.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "Filler_Eau",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true,
                    keepPausedDuringAction = true
                },

                // === USTENSILE (LOUCHE) ===
                new TutorialStep
                {
                    message = "Ça, c'est ma LOUCHE. Aligne 3 louches : tes ingrédients glissent vers le centre comme un aimant. Très pratique pour préparer un gros match juste après !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "Filler_Ustensile",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    resetGridBefore = true
                },
                new TutorialStep
                {
                    message = "Dernier essai ! Aligne 3 louches.",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "Filler_Ustensile",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = true,
                    keepPausedDuringAction = true
                },

                // === ACTION FINALE ===
                new TutorialStep
                {
                    message = "Tu connais tout maintenant ! Prépare ton Attiéké Poisson : aligne 3 ingrédients DIFFÉRENTS pour faire ton plat, et 3 aides IDENTIQUES pour leurs bonus. À toi !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.WaitForMatch,
                    targetId = "KitchenGrid",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    blockInputOutsideTarget = false,
                    resetGridBefore = true
                }
            };
        }

        /// <summary>
        /// Level 3 - Garba: Minimal guidance, autonomy phase.
        /// No market tutorial. Kitchen: just a fire management reminder.
        /// </summary>
        private static List<TutorialStep> GetLevel3Steps()
        {
            return new List<TutorialStep>
            {
                // === KITCHEN PHASE only ===
                new TutorialStep
                {
                    message = "Tu te débrouilles bien ! Aujourd'hui tous les fillers sont là. Gère bien ton feu, ne le laisse pas mourir !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    targetId = "FireGauge",
                    textPosition = TutorialTextPosition.Top,
                    showPointer = true,
                    autoAdvance = true,
                    autoAdvanceDelay = 4f
                },
                new TutorialStep
                {
                    message = "À partir de maintenant, c'est toi le chef ! Bonne chance mon petit !",
                    phase = "Kitchen",
                    requiredAction = TutorialActionType.None,
                    textPosition = TutorialTextPosition.Center,
                    showPointer = false,
                    autoAdvance = true,
                    autoAdvanceDelay = 3f
                }
            };
        }
    }
}
