using System;
using System.Collections.Generic;

namespace TidyRoom.Data
{
    [Serializable]
    public class LevelProgressEntry
    {
        public string levelId;
        public bool completed;
        public int bestStars;
        public int bestScore;
        public float bestFraction;
        public List<RoomArrangement> arrangements;
    }

    [Serializable]
    public class RoomArrangement
    {
        public List<PlacedItem> pieces=new List<PlacedItem>();
    }

    [Serializable]
    public struct PlacedItem
    {
        public string itemId,zoneId;
        public float x,y,angle,scaleX,scaleY;
        public int order;
        public bool stored;
    }

    [Serializable]
    public class StoryUnlockEntry
    {
        public string storyId;
        public string levelTitle;
        public string snippet;
    }

    [Serializable]
    public class DecorPosition
    {
        public string levelId, decorId;
        public float x, y;
    }

    [Serializable]
    public class PlayerSaveData
    {
        // Zero version identifies saves written before Pip's guide.
        public int guideVersion, guideStep, guideTips;
        public bool freeHintUsed, welcomeClaimed;
        public int coins = 100;
        public int lives = 5;
        public bool petEnabled = true;
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool hapticEnabled = true;
        public bool hintsEnabled = true;
        public bool notificationsEnabled = false;
        public string lastDailyCompletedKey = "";
        public string lastPlayDateKey = "";
        public int dailyStreak = 0;
        public int bestStreak;
        public int avatarIndex;
        public string boardToken;
        public int inviteCoinsReceived;
        public string weekStart;
        public int weeklyRoomsCompleted = 0;
        public int weeklyItemsCleaned = 0;
        public bool weeklyRoomsMissionClaimed = false;
        public bool weeklyItemsMissionClaimed = false;
        public List<string> unlockedDecorIds = new List<string>();
        public List<DecorPosition> decorPositions = new List<DecorPosition>();
        public List<string> equippedDecorIds = new List<string>();
        public List<string> foundStoryIds = new List<string>();
        public List<StoryUnlockEntry> foundStories = new List<StoryUnlockEntry>();
        public List<LevelProgressEntry> levelProgress = new List<LevelProgressEntry>();
    }
}
