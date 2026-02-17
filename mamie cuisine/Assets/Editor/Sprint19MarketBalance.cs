using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;
using MamieCuisine.Utils;

/// <summary>
/// Editor utility to batch-update all SO_LevelConfig assets with Sprint 19
/// market balance zone defaults (moves, caisses, parasites).
/// Run via: Mamie Cuisine > Sprint 19 > Apply Market Balance Defaults
/// </summary>
public static class Sprint19MarketBalance
{
    [MenuItem("Mamie Cuisine/Sprint 19/Apply Market Balance Defaults")]
    public static void ApplyMarketBalanceDefaults()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
        int updated = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            if (config == null) continue;

            int lvl = config.levelNumber;

            // Only set if the field is at default (0) — don't override manual tuning
            if (config.marketMoves == 0)
            {
                if (lvl <= 10) config.marketMoves = GameConstants.MARKET_MOVES_ZONE_1;
                else if (lvl <= 15) config.marketMoves = GameConstants.MARKET_MOVES_ZONE_2;
                else if (lvl <= 25) config.marketMoves = GameConstants.MARKET_MOVES_ZONE_3;
                else if (lvl <= 35) config.marketMoves = GameConstants.MARKET_MOVES_ZONE_4;
                else config.marketMoves = GameConstants.MARKET_MOVES_ZONE_5;
            }

            if (config.marketCaisseCount == 0)
            {
                if (lvl <= 10) config.marketCaisseCount = GameConstants.MARKET_CAISSES_ZONE_1;
                else if (lvl <= 15) config.marketCaisseCount = GameConstants.MARKET_CAISSES_ZONE_2;
                else if (lvl <= 25) config.marketCaisseCount = GameConstants.MARKET_CAISSES_ZONE_3;
                else if (lvl <= 35) config.marketCaisseCount = GameConstants.MARKET_CAISSES_ZONE_4;
                else config.marketCaisseCount = GameConstants.MARKET_CAISSES_ZONE_5;
            }

            if (config.marketCaisseHealth == 0)
            {
                if (lvl > 25) config.marketCaisseHealth = GameConstants.MARKET_CAISSE_HEALTH_HARD;
                else config.marketCaisseHealth = GameConstants.MARKET_CAISSE_HEALTH_DEFAULT;
            }

            if (config.marketParasiteCount == 0)
            {
                if (lvl <= 10) config.marketParasiteCount = GameConstants.MARKET_PARASITES_ZONE_1;
                else if (lvl <= 15) config.marketParasiteCount = GameConstants.MARKET_PARASITES_ZONE_2;
                else if (lvl <= 25) config.marketParasiteCount = GameConstants.MARKET_PARASITES_ZONE_3;
                else if (lvl <= 35) config.marketParasiteCount = GameConstants.MARKET_PARASITES_ZONE_4;
                else config.marketParasiteCount = GameConstants.MARKET_PARASITES_ZONE_5;
            }

            EditorUtility.SetDirty(config);
            updated++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Sprint19] Updated {updated} level configs with market balance defaults.");
        EditorUtility.DisplayDialog("Sprint 19 - Market Balance",
            $"Updated {updated} level configs with zone defaults.\n\n" +
            "Zone 1 (1-10): 30 moves, 0 caisses, 0 parasites\n" +
            "Zone 2 (11-15): 25 moves, 2 caisses, 1 parasite\n" +
            "Zone 3 (16-25): 22 moves, 4 caisses, 1 parasite\n" +
            "Zone 4 (26-35): 20 moves, 5 caisses (2HP), 2 parasites\n" +
            "Zone 5 (36-50): 18 moves, 6 caisses (2HP), 2 parasites",
            "OK");
    }
}
