using TidyRoom.Data;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Holds the selected LevelData and mode when transitioning from Main Menu / Level Select to Gameplay.
    /// </summary>
    public static class LevelSessionContext
    {
        public static LevelData SelectedLevel { get; set; }
        public static bool TimedMode { get; set; }
        public static bool IsDailyChallenge { get; set; }

        public static void SetLevel(LevelData level, bool timedMode = false, bool isDaily = false)
        {
            SelectedLevel = level;
            TimedMode = timedMode;
            IsDailyChallenge = isDaily;
        }
    }
}
