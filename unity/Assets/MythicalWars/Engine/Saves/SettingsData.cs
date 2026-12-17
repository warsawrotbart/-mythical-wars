namespace MythicalWars.Engine.Saves
{
    public sealed class SettingsData
    {
        public bool Cinematic { get; set; }
        public bool Fast { get; set; }
        public bool ReducedMotion { get; set; }
        public bool MusicEnabled { get; set; } = true;
        public int MusicVolume { get; set; } = 65;

        // 0 to 100 percent.
        public int Volume { get; set; } = 100;
    }
}
