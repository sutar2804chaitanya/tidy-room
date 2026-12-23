using TidyRoom.Data;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Holds the selected LevelData and mode when transitioning from Main Menu / Level Select to Gameplay.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class LevelSessionContext
    {
        public static LevelData SelectedLevel { get; set; }
        public static bool HomeReward { get; set; }
        public static bool TimedMode { get; set; }
        public static bool IsDailyChallenge { get; set; }
        public static string DailyKey { get; private set; }

        public static void SetLevel(LevelData level, bool timedMode = false, bool isDaily = false)
        {
            HomeReward = false;
            SelectedLevel = level;
            TimedMode = timedMode;
            IsDailyChallenge = isDaily;
            DailyKey = isDaily ? $"daily_{System.DateTime.Today:yyyyMMdd}" : null;
        }
    }
}
