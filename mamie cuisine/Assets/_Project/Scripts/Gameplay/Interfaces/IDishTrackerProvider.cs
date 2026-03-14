namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Provides access to dish production tracking for power-up effects.
    /// </summary>
    public interface IDishTrackerProvider
    {
        int DishMultiplier { get; }
        void AddMultiplier(string source, float value);
        void RemoveMultiplier(string source);
    }
}
