using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Populates market voice phrases for all Mamie SO assets.
    /// Run once via: Mamie Cuisine > Balance > Setup Market Phrases
    /// </summary>
    public static class MamieMarketPhrasesSetup
    {
        [MenuItem("Mamie Cuisine/Balance/Setup Market Phrases")]
        public static void SetupMarketPhrases()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_MamieData");
            int configured = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mamie = AssetDatabase.LoadAssetAtPath<SO_MamieData>(path);
                if (mamie == null) continue;

                Undo.RecordObject(mamie, "Setup Market Phrases");

                // Only populate if empty (don't overwrite custom phrases)
                if (mamie.bonAchatPhrases == null || mamie.bonAchatPhrases.Count == 0)
                {
                    mamie.bonAchatPhrases = new System.Collections.Generic.List<string>
                    {
                        "Bon choix !",
                        "Ah, ca c'est frais !",
                        "Prends prends, c'est bon ca !",
                        "Hmm, joli ingredient !"
                    };
                }

                if (mamie.panierMiPleinPhrases == null || mamie.panierMiPleinPhrases.Count == 0)
                {
                    mamie.panierMiPleinPhrases = new System.Collections.Generic.List<string>
                    {
                        "On avance bien !",
                        "Le panier se remplit, c'est bien !",
                        "Continue comme ca, on a bientot tout !"
                    };
                }

                if (mamie.caisseDetruitePhrases == null || mamie.caisseDetruitePhrases.Count == 0)
                {
                    mamie.caisseDetruitePhrases = new System.Collections.Generic.List<string>
                    {
                        "Voila, ca degage !",
                        "Pousse-toi de la !",
                        "Ah, enfin de la place !"
                    };
                }

                if (mamie.comboMarketPhrases == null || mamie.comboMarketPhrases.Count == 0)
                {
                    mamie.comboMarketPhrases = new System.Collections.Generic.List<string>
                    {
                        "Deh ! Quel talent !",
                        "Tu fais les courses comme un pro !",
                        "Eh eh, tu connais le marche !"
                    };
                }

                if (mamie.coupsBasPhrases == null || mamie.coupsBasPhrases.Count == 0)
                {
                    mamie.coupsBasPhrases = new System.Collections.Generic.List<string>
                    {
                        "Fais attention, il reste peu de coups !",
                        "Depeche-toi, le temps presse !",
                        "Il faut etre malin maintenant !"
                    };
                }

                EditorUtility.SetDirty(mamie);
                configured++;
                Debug.Log($"[MamieMarketPhrases] Configured {mamie.mamieName}: " +
                    $"BonAchat={mamie.bonAchatPhrases.Count}, " +
                    $"PanierMiPlein={mamie.panierMiPleinPhrases.Count}, " +
                    $"CaisseDetruite={mamie.caisseDetruitePhrases.Count}, " +
                    $"ComboMarket={mamie.comboMarketPhrases.Count}, " +
                    $"CoupsBas={mamie.coupsBasPhrases.Count}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MamieMarketPhrases] Done! {configured} Mamie(s) configured with market phrases.");
        }
    }
}
