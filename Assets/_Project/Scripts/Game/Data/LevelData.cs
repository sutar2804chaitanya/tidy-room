using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom.Data
{
    [Serializable]
    public class DropZoneData
    {
        public string zoneId;
        public string label;
        public Vector2 position;
        public Vector2 size = new Vector2(2.0f, 1.4f);
        public Color placeholderColor = new Color(0.8f, 0.85f, 0.9f, 0.45f);
        public float snapRadius = 1.6f;
        public bool isDustbin;
    }

    [Serializable]
    public class StainData
    {
        public string stainId;
        public Vector2 position;
        public Vector2 size = new Vector2(1.1f, 0.9f);
        public Color placeholderColor = new Color(0.45f, 0.32f, 0.20f, 0.78f);
        public Sprite sprite;
    }

    [CreateAssetMenu(fileName = "NewLevel", menuName = "Tidy Room/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Level Info")]
        public string levelId;
        public string levelTitle;
        public string characterName;
        public RoomType roomType;
        public float timedModeSeconds = 120f;
        public int coinReward = 50;

        [Header("Visuals")]
        public Sprite backgroundMessy;
        public Sprite backgroundClean;
        public Color roomBackgroundColor = new Color(0.98f, 0.95f, 0.90f);

        [Header("Clues & Habits")]
        public List<ClueEntry> clues = new List<ClueEntry>();

        [Header("Drop Zones & Dustbins")]
        public List<DropZoneData> zones = new List<DropZoneData>();

        [Header("Stains")]
        public List<StainData> stains = new List<StainData>();

        [Header("Items")]
        public List<RoomItemData> items = new List<RoomItemData>();
    }
}
