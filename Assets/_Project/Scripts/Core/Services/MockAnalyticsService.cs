using UnityEngine;

namespace Core.Services
{
    public class MockAnalyticsService : IAnalyticsService
    {
        public void LogLevelStart(string levelId)
            => Debug.Log($"[Analytics] Level Start: {levelId}");

        public void LogLevelComplete(string levelId, int stars, int score)
            => Debug.Log($"[Analytics] Level Complete: {levelId} | Stars: {stars} | Score: {score}");

        public void LogHintUsed(string levelId)
            => Debug.Log($"[Analytics] Hint Used: {levelId}");
    }
}
