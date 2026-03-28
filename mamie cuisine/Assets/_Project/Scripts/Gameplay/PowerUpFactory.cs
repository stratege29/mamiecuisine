using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Factory for creating power-up instances from their enum type.
    /// </summary>
    public static class PowerUpFactory
    {
        public static IPowerUp Create(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => new EventailDeMamieEffect(),
                PowerUpType.OeilDeMamie => new OeilDeMamieEffect(),
                PowerUpType.CharbonArdent => new CharbonArdentEffect(),
                PowerUpType.LoucheDeMamie => new LoucheDeMamieEffect(),
                PowerUpType.PilonDestructeur => new PilonDestructeurEffect(),
                PowerUpType.PimentAtomique => new PimentAtomiqueEffect(),
                PowerUpType.CoupDePouceDeMamie => new CoupDePouceDeMamieEffect(),
                PowerUpType.MaggiSecret => new MaggiSecretEffect(),
                PowerUpType.CanariDeGrandMere => new CanariDeGrandMereEffect(),
                PowerUpType.MamieAdjoua => new MamieAdjouaEffect(),
                _ => null
            };
        }
    }
}
