using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    public class MaggiSecretEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.MaggiSecret;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.MaggiSecret);
        public PowerUpRarity Rarity => PowerUpRarity.Epic;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => false;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[MaggiSecret] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[MaggiSecret] GridData is null.");
                return false;
            }

            if (context.RecipeIngredients == null || context.RecipeIngredients.Length == 0)
            {
                Debug.LogWarning("[MaggiSecret] No recipe ingredients available.");
                return false;
            }

            var grid = context.GridData;
            var recipe = context.RecipeIngredients;
            var affected = new System.Collections.Generic.List<Vector2Int>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row) as Tile;
                    if (tile == null) continue;
                    if (tile.Type != TileType.Maggi) continue;

                    var replacement = recipe[Random.Range(0, recipe.Length)];
                    tile.SetType(replacement);
                    affected.Add(new Vector2Int(col, row));
                }
            }

            if (affected.Count == 0)
            {
                Debug.Log("[MaggiSecret] No Maggi tiles found on the grid.");
                return false;
            }

            _remainingUses--;

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "MaggiSecret",
                Position = affected[0],
                AffectedPositions = affected.ToArray(),
                IsMegaCombo = false
            });

            Debug.Log($"[MaggiSecret] Transformed {affected.Count} Maggi tiles into recipe ingredients.");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime) { }
        public void Deactivate() { }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }
    }
}
