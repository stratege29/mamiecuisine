using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay.Beverage
{
    public class IceCubeEffect
    {
        public void OnIceCubeMatched(int matchCount, LiquidLevelManager liquid, FaucetController faucet)
        {
            liquid.LowerLevel(GameConstants.BEVERAGE_LIQUID_DROP_ICECUBE);

            if (matchCount >= 4)
            {
                faucet.Freeze(GameConstants.BEVERAGE_FREEZE_DURATION);
            }
        }

        public void OnSpecialCombo(string specialType, LiquidLevelManager liquid, FaucetController faucet)
        {
            switch (specialType)
            {
                case "Elan":
                    faucet.Freeze(GameConstants.BEVERAGE_FREEZE_ELAN_COMBO);
                    break;
                case "Explosion":
                    liquid.LowerLevel(GameConstants.BEVERAGE_LIQUID_DROP_EXPLOSION_COMBO);
                    break;
                case "Tornade":
                    faucet.Freeze(GameConstants.BEVERAGE_FREEZE_TORNADE_COMBO);
                    break;
            }
        }
    }
}
