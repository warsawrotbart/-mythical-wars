namespace MythicalWars.Engine.Saves
{
    public sealed class SettingsData
    {
        public bool Fast { get; set; }
        public bool ReducedMotion { get; set; }

        // 0 to 100 percent.
        public int Volume { get; set; } = 100;
    }
}
