using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Factory for creating power-up instances from their enum type.
    /// Follows the same pattern as MamieConstraintFactory.
    /// </summary>
    public static class PowerUpFactory
    {
        /// <summary>
        /// Creates a new IPowerUp instance for the given type.
        /// Returns null for PowerUpType.None or unknown types.
        /// </summary>
        /// <param name="type">The power-up type to instantiate.</param>
        /// <returns>A fresh IPowerUp instance, or null.</returns>
        public static IPowerUp Create(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.PoussePousse => new PoussePousseEffect(),
                PowerUpType.AllumeFeu => new AllumeFeuEffect(),
                PowerUpType.Melangeur => new MelangeurEffect(),
                PowerUpType.OeilDeMamie => new OeilDeMamieEffect(),
                PowerUpType.PanierDAvance => new PanierDAvanceEffect(),
                PowerUpType.Pilon => new PilonEffect(),
                PowerUpType.MainDeMamie => new MainDeMamieEffect(),
                PowerUpType.Sablier => new SablierEffect(),
                // DerniereChance is not a standard IPowerUp; handled by DerniereChanceManager
                _ => throw new System.ArgumentException($"Unknown PowerUpType: {type}")
            };
        }
    }
}
