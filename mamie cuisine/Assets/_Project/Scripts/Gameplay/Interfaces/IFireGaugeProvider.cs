namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Provides access to fire gauge state for power-up effects.
    /// </summary>
    public interface IFireGaugeProvider
    {
        float CurrentValue { get; }
        float MaxValue { get; }
        void AddFire(float amount);
        void SetFire(float value);
        void LockGauge(bool locked);
    }
}
