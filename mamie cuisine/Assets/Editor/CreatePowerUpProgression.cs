using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;

/// <summary>
/// Editor script to create and populate the SO_PowerUpProgression asset
/// with the 9 milestone unlocks and 3 victory pools.
/// Menu: Mamie Cuisine > Create PowerUp Progression Asset
/// </summary>
public static class CreatePowerUpProgression
{
    [MenuItem("Mamie Cuisine/Create PowerUp Progression Asset")]
    public static void Create()
    {
        var asset = ScriptableObject.CreateInstance<SO_PowerUpProgression>();

        // 9 milestone unlocks (pedagogical order)
        asset.milestones = new SO_PowerUpProgression.MilestoneReward[]
        {
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 2,
                powerUpType = PowerUpType.PoussePousse,
                tutorialTitleFR = "NOUVEAU ! Pousse-pousse",
                tutorialDescFR = "Tu gagnes un Pousse-pousse ! +5s de budget au marche"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 3,
                powerUpType = PowerUpType.AllumeFeu,
                tutorialTitleFR = "NOUVEAU ! Allume-feu",
                tutorialDescFR = "Tu gagnes un Allume-feu ! Le feu demarre plus fort en cuisine"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 5,
                powerUpType = PowerUpType.Sablier,
                tutorialTitleFR = "NOUVEAU ! Le Sablier",
                tutorialDescFR = "Le Sablier booste ton feu de +15 au debut"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 7,
                powerUpType = PowerUpType.Melangeur,
                tutorialTitleFR = "NOUVEAU ! Le Melangeur",
                tutorialDescFR = "Le Melangeur melange toutes les tuiles. Utile quand tu es bloque !"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 10,
                powerUpType = PowerUpType.PanierDAvance,
                tutorialTitleFR = "NOUVEAU ! Panier d'Avance",
                tutorialDescFR = "Tu commences le marche avec des ingredients deja collectes"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 13,
                powerUpType = PowerUpType.Pilon,
                tutorialTitleFR = "NOUVEAU ! Le Pilon",
                tutorialDescFR = "Le Pilon detruit la tuile de ton choix"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 16,
                powerUpType = PowerUpType.MainDeMamie,
                tutorialTitleFR = "NOUVEAU ! Main de Mamie",
                tutorialDescFR = "Echange 2 tuiles librement. Puissant !"
            },
            new SO_PowerUpProgression.MilestoneReward
            {
                levelNumber = 20,
                powerUpType = PowerUpType.DerniereChance,
                tutorialTitleFR = "NOUVEAU ! Derniere Chance",
                tutorialDescFR = "Si le feu s'eteint, Derniere Chance te sauve !"
            }
        };

        // 3 victory pools (3-star bonus by level range)
        asset.victoryPools = new SO_PowerUpProgression.VictoryPool[]
        {
            new SO_PowerUpProgression.VictoryPool
            {
                minLevel = 1,
                maxLevel = 10,
                pool = new PowerUpType[]
                {
                    PowerUpType.OeilDeMamie,
                    PowerUpType.PoussePousse,
                    PowerUpType.AllumeFeu
                }
            },
            new SO_PowerUpProgression.VictoryPool
            {
                minLevel = 11,
                maxLevel = 20,
                pool = new PowerUpType[]
                {
                    PowerUpType.Sablier,
                    PowerUpType.Melangeur,
                    PowerUpType.PanierDAvance
                }
            },
            new SO_PowerUpProgression.VictoryPool
            {
                minLevel = 21,
                maxLevel = 999,
                pool = new PowerUpType[]
                {
                    PowerUpType.Pilon,
                    PowerUpType.MainDeMamie,
                    PowerUpType.DerniereChance
                }
            }
        };

        // Save asset
        const string path = "Assets/_Project/Data/PowerUpProgression.asset";
        string dir = System.IO.Path.GetDirectoryName(path);
        if (!AssetDatabase.IsValidFolder(dir))
        {
            System.IO.Directory.CreateDirectory(
                System.IO.Path.Combine(Application.dataPath, "../", dir));
            AssetDatabase.Refresh();
        }

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;

        Debug.Log($"[CreatePowerUpProgression] Created asset at {path} with {asset.milestones.Length} milestones and {asset.victoryPools.Length} victory pools.");
    }
}
