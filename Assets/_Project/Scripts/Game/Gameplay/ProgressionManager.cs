using Core.Audio;
using Core.Save;
using Core.Services;
using TidyRoom.Data;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Handles coins, level completion records, story unlocks, decoration unlocks,
    /// and player preferences (including the gentle pet toggle).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ProgressionManager : MonoBehaviour
    {
        private const string SaveFileName = "tidy_room_save.json";

        public static ProgressionManager Instance { get; private set; }
        public PlayerSaveData Data { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            LoadProgress();
            RefreshCalendar();
        }

        public static int LoginBonus(int day) => Mathf.Min(75, 10 + day * 5);

        public bool MissionReady =>
            (!Data.weeklyRoomsMissionClaimed && Data.weeklyRoomsCompleted >= 5) ||
            (!Data.weeklyItemsMissionClaimed && Data.weeklyItemsCleaned >= 20);

        public void RefreshCalendar()
        {
            var date = System.DateTime.Today;
            Data.bestStreak = Mathf.Max(Data.bestStreak, Data.dailyStreak);
            string monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7)).ToString("yyyyMMdd");
            if (Data.weekStart != monday)
            {
                Data.weekStart = monday;
                Data.weeklyRoomsCompleted = Data.weeklyItemsCleaned = 0;
                Data.weeklyItemsMissionClaimed = Data.weeklyRoomsMissionClaimed = false;
                SaveProgress();
            }
            string today = date.ToString("yyyyMMdd");
            if (Data.lastPlayDateKey == today) return;

            string yesterday = date.AddDays(-1).ToString("yyyyMMdd");
            if (Data.lastPlayDateKey == yesterday)
            {
                Data.dailyStreak = Mathf.Max(1, Data.dailyStreak + 1);
            }
            else
            {
                Data.dailyStreak = 1;
            }

            Data.lastPlayDateKey = today;
            Data.bestStreak = Mathf.Max(Data.bestStreak, Data.dailyStreak);
            int bonus = LoginBonus(Data.dailyStreak);
            Data.coins += bonus;
            SaveProgress();
        }

        public void IncrementWeeklyItemsCleaned(int amount = 1)
        {
            RefreshCalendar();
            Data.weeklyItemsCleaned += amount;
            DeferProgress();
        }

        public bool ClaimWeeklyRoomsMission()
        {
            RefreshCalendar();
            if (Data.weeklyRoomsMissionClaimed || Data.weeklyRoomsCompleted < 5) return false;
            Data.weeklyRoomsMissionClaimed = true;
            Data.coins += 100;
            SaveProgress();
            return true;
        }

        public bool ClaimWeeklyItemsMission()
        {
            RefreshCalendar();
            if (Data.weeklyItemsMissionClaimed || Data.weeklyItemsCleaned < 20) return false;
            Data.weeklyItemsMissionClaimed = true;
            Data.coins += 75;
            SaveProgress();
            return true;
        }

        public void LoadProgress()
        {
            bool existing=SaveManager.Exists(SaveFileName);
            Data = SaveManager.Load<PlayerSaveData>(SaveFileName);
            if(Data.guideVersion==0)
            {
                Data.guideVersion=1;
                if(existing)
                {
                    Data.guideStep=6;
                    Data.guideTips=15;
                    Data.freeHintUsed=Data.welcomeClaimed=true;
                }
            }
            SyncAudioSettings();
        }

        private void Start()
        {
            SyncAudioSettings();
        }

        public void SyncAudioSettings()
        {
            if (Data == null) return;
            HapticManager.Enabled = Data.hapticEnabled;
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.SetSoundEnabled(Data.soundEnabled);
            AudioManager.Instance.SetMusicEnabled(Data.musicEnabled);
        }

        // Coalesce the weekly counter and in-room progress into one disk
        // write after the placement animation. Purchases and wins still save immediately.
        private float flushAt;
        private void DeferProgress() => flushAt=Time.unscaledTime+.5f;
        private void LateUpdate()
        {
            if (flushAt>0 && Time.unscaledTime>=flushAt) SaveProgress();
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && flushAt>0) SaveProgress();
        }
        private void OnApplicationQuit()
        {
            if (flushAt>0) SaveProgress();
        }

        public void SaveProgress()
        {
            flushAt=0;
            SaveManager.Save(Data, SaveFileName);
        }

        public void RecordAttempt(string id, float fraction)
        {
            var entry=Data.levelProgress.Find(p=>p.levelId==id);
            if(entry==null)
            {
                entry=new LevelProgressEntry{levelId=id};
                Data.levelProgress.Add(entry);
            }
            if(entry.completed || fraction<=entry.bestFraction) return;
            entry.bestFraction=fraction;
            DeferProgress();
        }

        public float BestFraction(string id)
        {
            var entry=Data.levelProgress.Find(p=>p.levelId==id);
            return entry==null?0:entry.completed?1:entry.bestFraction;
        }

        public void RecordLevelComplete(string levelId, int stars, int score, int coinReward,RoomArrangement arrangement=null)
        {
            LevelProgressEntry entry = Data.levelProgress.Find(p => p.levelId == levelId);
            if (entry == null)
            {
                entry = new LevelProgressEntry { levelId = levelId };
                Data.levelProgress.Add(entry);
            }

            entry.completed = true;
            if(arrangement!=null)
            {
                entry.arrangements ??= new System.Collections.Generic.List<RoomArrangement>();
                // Identical replays share a snapshot. Preserve different player layouts.
                if(!entry.arrangements.Exists(a=>a?.pieces!=null &&
                    System.Linq.Enumerable.SequenceEqual(a.pieces,arrangement.pieces)))
                    entry.arrangements.Add(arrangement);
            }
            if (stars > entry.bestStars) entry.bestStars = stars;
            if (score > entry.bestScore) entry.bestScore = score;

            Data.coins += coinReward;
            RefreshCalendar();
            Data.weeklyRoomsCompleted++;
            SaveProgress();
        }

        public bool IsLevelCompleted(string levelId)
        {
            LevelProgressEntry entry = Data.levelProgress.Find(p => p.levelId == levelId);
            return entry != null && entry.completed;
        }

        public bool TryUnlockDecor(string decorId, int cost)
        {
            if (Data.unlockedDecorIds.Contains(decorId)) return true;
            if (Data.coins < cost) return false;

            Data.coins -= cost;
            Data.unlockedDecorIds.Add(decorId);
            SaveProgress();
            return true;
        }

        public void UnlockStory(string storyId, string levelTitle = "", string snippet = "")
        {
            if (string.IsNullOrEmpty(storyId)) return;

            if (!Data.foundStoryIds.Contains(storyId))
            {
                Data.foundStoryIds.Add(storyId);
            }

            if (Data.foundStories.Find(s => s.storyId == storyId) == null)
            {
                Data.foundStories.Add(new StoryUnlockEntry
                {
                    storyId = storyId,
                    levelTitle = levelTitle,
                    snippet = string.IsNullOrEmpty(snippet) ? storyId : snippet
                });
            }

            SaveProgress();
        }

        public Vector2 DecorLocation(string level, string decor, Vector2 fallback)
        {
            var found=Data.decorPositions?.Find(p=>p.levelId==level && p.decorId==decor);
            return found==null ? fallback : new Vector2(found.x,found.y);
        }

        public void MoveDecor(string level, string decor, Vector2 point)
        {
            if (!Data.equippedDecorIds.Contains(decor)) return;
            Data.decorPositions ??= new System.Collections.Generic.List<DecorPosition>();
            var pos=Data.decorPositions.Find(p=>p.levelId==level && p.decorId==decor);
            if (pos==null)
            {
                pos=new DecorPosition { levelId=level,decorId=decor };
                Data.decorPositions.Add(pos);
            }
            pos.x=point.x;
            pos.y=point.y;
            SaveProgress();
        }

        public void SetPetEnabled(bool enabled)
        {
            Data.petEnabled = enabled;
            SaveProgress();
        }

        public void SetSoundEnabled(bool enabled)
        {
            Data.soundEnabled = enabled;
            SyncAudioSettings();
            SaveProgress();
        }

        public void SetMusicEnabled(bool enabled)
        {
            Data.musicEnabled = enabled;
            SyncAudioSettings();
            SaveProgress();
        }

        public void SetHapticEnabled(bool enabled)
        {
            Data.hapticEnabled = enabled;
            HapticManager.Enabled = enabled;
            SaveProgress();
        }

        public void SetHintsEnabled(bool enabled)
        {
            Data.hintsEnabled = enabled;
            SaveProgress();
        }

        public void SetNotificationsEnabled(bool enabled)
        {
            Data.notificationsEnabled = enabled;
            SaveProgress();
        }

        public bool UseHint()
        {
            if(Data.freeHintUsed) return TrySpendCoins(20);
            Data.freeHintUsed=true;
            SaveProgress();
            return true;
        }

        public bool FirstTip(int flag)
        {
            if((Data.guideTips & flag)!=0) return false;
            Data.guideTips|=flag;
            SaveProgress();
            return true;
        }

        public bool TrySpendCoins(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            SaveProgress();
            return true;
        }

        public bool ToggleEquipDecor(string decorId)
        {
            if (!Data.unlockedDecorIds.Contains(decorId)) return false;
            if (Data.equippedDecorIds.Contains(decorId))
            {
                Data.equippedDecorIds.Remove(decorId);
                SaveProgress();
                return false;
            }
            Data.equippedDecorIds.Add(decorId);
            SaveProgress();
            return true;
        }

        public void ResetProgress()
        {
            // Resetting progress preserves accessibility and sound preferences.
            Data=new PlayerSaveData {
                guideVersion=1,
                petEnabled=Data.petEnabled, soundEnabled=Data.soundEnabled, musicEnabled=Data.musicEnabled,
                hapticEnabled=Data.hapticEnabled, hintsEnabled=Data.hintsEnabled,
                notificationsEnabled=Data.notificationsEnabled
            };
            RefreshCalendar();
            SyncAudioSettings();
            SaveProgress();
        }

        public int CompleteDaily(string dailyKey, int reward)
        {
            RefreshCalendar();
            // A replay left open overnight must not consume the new challenge.
            if (dailyKey != "daily_" + Data.lastPlayDateKey || IsDailyCompleted(dailyKey)) return 0;
            Data.lastDailyCompletedKey = dailyKey;
            Data.coins += reward;
            SaveProgress();
            return reward;
        }

        public bool IsDailyCompleted(string dailyKey)
        {
            return Data.lastDailyCompletedKey == dailyKey;
        }
    }
}
