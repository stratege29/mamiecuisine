using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    public class CoupDePouceDeMamieEffect : IPowerUp
    {
        private int _remainingUses = 1;

        private static readonly TileType[] SpecialTypes = new TileType[]
        {
            TileType.Elan,
            TileType.Tornade,
            TileType.Explosion
        };

        public PowerUpType PowerUpType => PowerUpType.CoupDePouceDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.CoupDePouceDeMamie);
        public PowerUpRarity Rarity => PowerUpRarity.Rare;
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
                Debug.Log("[CoupDePouceDeMamie] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[CoupDePouceDeMamie] GridData is null.");
                return false;
            }

            var grid = context.GridData;
            int totalCells = grid.Cols * grid.Rows;

            // Collect non-empty, non-special positions
            var candidates = new System.Collections.Generic.List<Vector2Int>(totalCells);
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var matchable = grid.GetTile(col, row);
                    if (matchable == null) continue;
                    var tile = matchable as Tile;
                    if (tile == null) continue;
                    if (TileTypeHelper.IsSpecial(tile.Type)) continue;
                    candidates.Add(new Vector2Int(col, row));
                }
            }

            if (candidates.Count == 0)
            {
                Debug.Log("[CoupDePouceDeMamie] No valid tiles to transform.");
                return false;
            }

            int count = Mathf.Min(GameConstants.COUP_DE_POUCE_SPECIAL_COUNT, candidates.Count);
            var affected = new Vector2Int[count];

            // Fisher-Yates partial shuffle to pick random positions
            for (int i = 0; i < count; i++)
            {
                int randomIndex = Random.Range(i, candidates.Count);
                var temp = candidates[randomIndex];
                candidates[randomIndex] = candidates[i];
                candidates[i] = temp;

                var pos = candidates[i];
                var randomSpecial = SpecialTypes[Random.Range(0, SpecialTypes.Length)];

                // Convert TileType enum to SpecialTileType for factory creation
                var specialType = randomSpecial switch
                {
                    TileType.Elan => SpecialTileType.Elan,
                    TileType.Tornade => SpecialTileType.Tornade,
                    TileType.Explosion => SpecialTileType.Explosion,
                    _ => SpecialTileType.None
                };

                if (specialType != SpecialTileType.None)
                {
                    bool isHorizontal = Random.value > 0.5f; // Random orientation for Elan
                    var specialTile = SpecialTileFactory.CreateSpecial(specialType, pos, isHorizontal);
                    grid.SetTile(pos.x, pos.y, specialTile);

                    // Publish creation event for VFX/SFX
                    GameEvents.Publish(new GameEvents.SpecialTileCreatedEvent
                    {
                        SpecialType = SpecialTileFactory.GetSpecialName(specialType),
                        Position = pos,
                        IsHorizontal = isHorizontal
                    });
                }

                affected[i] = pos;
            }

            _remainingUses--;

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "CoupDePouceDeMamie",
                Position = affected[0],
                AffectedPositions = affected,
                IsMegaCombo = false
            });

            Debug.Log($"[CoupDePouceDeMamie] Spawned {count} special tiles.");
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
