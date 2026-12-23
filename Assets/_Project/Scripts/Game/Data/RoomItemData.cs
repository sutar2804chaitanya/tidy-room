using System;
using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom.Data
{
    [Serializable]
    public class RoomItemData
    {
        public string itemId;
        public string displayName;
        public ItemCategory category;
        public Sprite sprite;
        public Sprite foldedSprite;
        public Color placeholderColor = Color.white;
        public Vector2 startPosition;
        public Vector2 itemSize = new Vector2(1.2f, 1.2f);
        public float startRotationZ;
        public bool allowRotation = true;
        [Tooltip("Occupied cells of the upright sprite, from bottom left. Empty means one cell.")]
        public Vector2Int[] footprint;
        public bool isHiddenStoryItem;
        public string storySnippet;
        public List<string> validZoneIds = new List<string>();
    }
}
