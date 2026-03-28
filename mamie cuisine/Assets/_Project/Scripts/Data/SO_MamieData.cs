using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject describing a Mamie character (boss).
    /// Contains identity, personality, dialogue lines, and portrait reference.
    ///
    /// Create one asset per Mamie via: Assets > Create > Mamie Cuisine > Data > Mamie Data
    /// </summary>
    [CreateAssetMenu(fileName = "Mamie_New", menuName = "Mamie Cuisine/Data/Mamie Data")]
    public class SO_MamieData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Mamie's display name (e.g., Adjoua, Affoue, Lou).")]
        public string mamieName;

        [Tooltip("City or region associated with this Mamie.")]
        public string cityName;

        [Tooltip("Short personality description (e.g., 'Stricte mais juste').")]
        public string personality;

        [Header("Portrait")]
        [Tooltip("Portrait sprite for dialogue and banner. Null = use placeholder.")]
        public Sprite portrait;

        [Tooltip("Face parts for animated portrait. Null = use static portrait sprite.")]
        public SO_MamieFaceParts faceParts;

        [Header("Dialogue - Introduction")]
        [Tooltip("Lines spoken before the challenge starts. Shown sequentially.")]
        public List<string> introDialogues = new List<string>();

        [Header("Dialogue - Victory")]
        [Tooltip("Lines spoken after player wins with 1 star (moue).")]
        public List<string> victory1StarDialogues = new List<string>();

        [Tooltip("Lines spoken after player wins with 2 stars (sourire).")]
        public List<string> victory2StarDialogues = new List<string>();

        [Tooltip("Lines spoken after player wins with 3 stars (danse).")]
        public List<string> victory3StarDialogues = new List<string>();

        [Header("Dialogue - Defeat")]
        [Tooltip("Lines spoken after player loses the challenge.")]
        public List<string> defeatDialogues = new List<string>();

        [Header("Constraint Announcement")]
        [Tooltip("Short text announcing the constraint (e.g., 'Sans Maggi !' or 'Vite vite !').")]
        public string constraintAnnouncement;

        [Header("Voice Comments (Couche 1)")]
        [Tooltip("Phrases for good match (e.g., 'Ca c'est bien !').")]
        public List<string> bonCoupPhrases = new List<string>();

        [Tooltip("Phrases for combo x3+ (e.g., 'Djakouadjo ! Tu geres oh !').")]
        public List<string> comboPhrases = new List<string>();

        [Tooltip("Phrases when fire is low (e.g., 'Attention ! Le feu va mourir !').")]
        public List<string> feuBaissePhrases = new List<string>();

        [Tooltip("Phrases when a dish is produced (e.g., 'Hmm, ca sent bon !').")]
        public List<string> platProduitPhrases = new List<string>();

        [Tooltip("Phrases on failure (e.g., 'C'est pas grave, recommence !').")]
        public List<string> echecPhrases = new List<string>();

        [Tooltip("Phrases on inactivity (e.g., 'Tu dors la ?').")]
        public List<string> inactivitePhrases = new List<string>();

        [Header("Voice Comments - Market (Couche 1b)")]
        [Tooltip("Phrases when a recipe ingredient is collected (e.g., 'Bon choix !').")]
        public List<string> bonAchatPhrases = new List<string>();

        [Tooltip("Phrases when basket is half full (e.g., 'On avance bien !').")]
        public List<string> panierMiPleinPhrases = new List<string>();

        [Tooltip("Phrases when a caisse is destroyed (e.g., 'Voila, ca degage !').")]
        public List<string> caisseDetruitePhrases = new List<string>();

        [Tooltip("Phrases for combo x3+ at market (e.g., 'Deh ! Quel talent !').")]
        public List<string> comboMarketPhrases = new List<string>();

        [Tooltip("Phrases when moves are running low (e.g., 'Fais attention aux coups !').")]
        public List<string> coupsBasPhrases = new List<string>();

        [Header("Voice Comments - Power-Ups (Couche 1c)")]
        [Tooltip("Phrases when a power-up is activated (e.g., 'Bam ! Le pilon a parle !').")]
        public List<string> powerUpPhrases = new List<string>();

        [Tooltip("Phrases when a power-up is purchased mid-game (e.g., 'Bonne idee !').")]
        public List<string> powerUpAchatPhrases = new List<string>();

        [Tooltip("Phrases when player can't afford a power-up (e.g., 'Faut economiser !').")]
        public List<string> pasAssezCaurisPhrases = new List<string>();

        [Header("Hostess Screens (Couche 2)")]
        [Tooltip("Pre-market dialogue (e.g., 'Aujourd'hui on fait du garba !').")]
        public List<string> preMarketDialogues = new List<string>();

        [Tooltip("Pre-kitchen dialogue (e.g., 'T'as pas beaucoup de poisson...').")]
        public List<string> preKitchenDialogues = new List<string>();

        [Tooltip("Post-kitchen dialogue for good basket quality.")]
        public List<string> basketGoodDialogues = new List<string>();

        [Tooltip("Post-kitchen dialogue for average basket quality.")]
        public List<string> basketAverageDialogues = new List<string>();

        [Tooltip("Post-kitchen dialogue for poor basket quality.")]
        public List<string> basketPoorDialogues = new List<string>();

        [Header("Gallery (Couche 4)")]
        [Tooltip("Mamie's culinary specialty (e.g., 'Garba, Alloco').")]
        public string culinarySpecialty;

        [Tooltip("Short biography for gallery view.")]
        [TextArea(2, 4)]
        public string biography;

        /// <summary>
        /// Returns the appropriate victory dialogue list based on star count.
        /// </summary>
        public List<string> GetVictoryDialogues(int stars)
        {
            return stars switch
            {
                3 => victory3StarDialogues.Count > 0 ? victory3StarDialogues : victory2StarDialogues,
                2 => victory2StarDialogues.Count > 0 ? victory2StarDialogues : victory1StarDialogues,
                _ => victory1StarDialogues
            };
        }

        /// <summary>
        /// Returns a random phrase for the given voice trigger type.
        /// Returns null if no phrases are configured for that trigger.
        /// </summary>
        public string GetRandomVoicePhrase(string triggerType)
        {
            var phrases = triggerType switch
            {
                "BonCoup" => bonCoupPhrases,
                "Combo" => comboPhrases,
                "FeuBaisse" => feuBaissePhrases,
                "PlatProduit" => platProduitPhrases,
                "Echec" => echecPhrases,
                "Inactivite" => inactivitePhrases,
                // Market triggers
                "BonAchat" => bonAchatPhrases,
                "PanierMiPlein" => panierMiPleinPhrases,
                "CaisseDetruite" => caisseDetruitePhrases,
                "ComboMarket" => comboMarketPhrases,
                "CoupsBas" => coupsBasPhrases,
                // Power-up triggers
                "PowerUp" => powerUpPhrases,
                "PowerUpAchat" => powerUpAchatPhrases,
                "PasAssezCauris" => pasAssezCaurisPhrases,
                _ => null
            };

            if (phrases == null || phrases.Count == 0) return null;
            return phrases[Random.Range(0, phrases.Count)];
        }

        /// <summary>
        /// Returns the basket quality dialogue based on quality rating.
        /// </summary>
        public string GetBasketDialogue(string quality)
        {
            var dialogues = quality switch
            {
                "Good" => basketGoodDialogues,
                "Average" => basketAverageDialogues,
                "Poor" => basketPoorDialogues,
                _ => basketAverageDialogues
            };

            if (dialogues == null || dialogues.Count == 0) return "";
            return dialogues[Random.Range(0, dialogues.Count)];
        }
    }
}
