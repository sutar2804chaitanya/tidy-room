using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom.Data
{
    public enum ZoneBehavior
    {
        Surface,    // Bed, desk, table, sofa — items stay visible on top
        Shelf,      // Bookshelf, rack, shelf — items snap upright into exact slots
        Container   // Wardrobe, fridge, toy box, dustbin, cabinet — item shrinks inside & disappears
    }

    [Serializable]
    public class ZoneSlotData
    {
        public Vector2 bottomCenter;
        public Vector2 maxSize;
        public float rotationZ = 0f;
        public int sortingOrder = 4;
    }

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
        public ZoneBehavior behavior = ZoneBehavior.Surface;
        [Tooltip("Optional packing grid (columns, rows). Leave zero for authored room slots.")]
        public Vector2Int gridSize;
        public List<ZoneSlotData> customSlots = new List<ZoneSlotData>();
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
        public int number;
        public string chapterStory;
        public bool Ordered => number == 9 || number == 11 || number == 14 || number == 17 || number == 21;
        public string chapterName = "Cozy Home";
        public string difficultyLabel = "Easy";
        public string mechanicTag = "Placement";
        public string characterName;
        public RoomType roomType;
        public float timedModeSeconds = 150f;
        public int coinReward = 50;

        [Header("Visuals")]
        public Sprite backgroundMessy;
        public Sprite backgroundClean;
        [Tooltip("Initial wall art position before the player moves it.")]
        public Vector2 posterAnchor = new Vector2(-1.51f,1.85f);
        public Color roomBackgroundColor = new Color(0.98f, 0.95f, 0.90f);

        [Header("Clues & Habits")]
        public List<ClueEntry> clues = new List<ClueEntry>();

        [Header("Drop Zones & Dustbins")]
        public List<DropZoneData> zones = new List<DropZoneData>();
        [Tooltip("Optional room-wide packing board, in cells. Uses the camera's playable width.")]
        public Vector2Int roomGrid;
        public bool UsesRoomGrid => number==24 || (roomGrid.x>0 && roomGrid.y>0);

        [Header("Stains")]
        public List<StainData> stains = new List<StainData>();

        [Header("Items")]
        public List<RoomItemData> items = new List<RoomItemData>();
    }
}
