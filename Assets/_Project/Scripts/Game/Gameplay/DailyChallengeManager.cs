using System;
using System.Collections.Generic;
using TidyRoom.Data;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Simple offline Daily Challenge selector.
    /// Uses today's local date as a deterministic seed so everyone gets a fresh
    /// room challenge each day without needing a backend server.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class DailyChallengeManager : MonoBehaviour
    {
        public static DailyChallengeManager Instance { get; private set; }

        [SerializeField] private List<LevelData> challengePool = new List<LevelData>();
        [SerializeField] private int bonusCoinReward = 75;

        public int BonusCoinReward => bonusCoinReward;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public LevelData GetTodaysChallenge()
        {
            if (challengePool == null || challengePool.Count == 0)
            {
                return null;
            }

            DateTime today = DateTime.Today;
            int daySeed = today.Year * 10000 + today.Month * 100 + today.Day;
            int index = Mathf.Abs(daySeed) % challengePool.Count;
            return challengePool[index];
        }

        public string GetTodaysChallengeKey()
        {
            return $"daily_{DateTime.Today:yyyyMMdd}";
        }
    }
}
