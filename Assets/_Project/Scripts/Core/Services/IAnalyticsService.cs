namespace Core.Services
{
    public interface IAnalyticsService
    {
        void LogLevelStart(string levelId);
        void LogLevelComplete(string levelId, int stars, int score);
        void LogHintUsed(string levelId);
    }
}
