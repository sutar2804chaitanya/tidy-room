using System.Collections.Generic;
using TidyRoom.Data;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Editor validator ensuring every LevelData asset has reachable zones,
    /// valid clue targets, and in-bounds item positions so every level is completable.
    /// </summary>
    public static class TidyRoomLevelValidator
    {
        private const string LevelsFolder = "Assets/_Project/ScriptableObjects/Levels";

        [MenuItem("Tidy Room/Validate All Levels")]
        public static bool ValidateAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
            if (guids.Length == 0)
            {
                Debug.LogError("[Validator] No LevelData assets found in " + LevelsFolder);
                return false;
            }

            int errors = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (level == null) continue;

                HashSet<string> zoneIds = new HashSet<string>();
                foreach (DropZoneData z in level.zones)
                {
                    if (!string.IsNullOrEmpty(z.zoneId)) zoneIds.Add(z.zoneId);
                }

                if (zoneIds.Count == 0)
                {
                    Debug.LogError($"[Validator] {level.levelId}: No drop zones defined.");
                    errors++;
                }

                HashSet<string> itemIds = new HashSet<string>();
                int draggableCount = 0;

                foreach (RoomItemData item in level.items)
                {
                    itemIds.Add(item.itemId);
                    if (Mathf.Abs(item.startPosition.x) > 2.8f || item.startPosition.y < -5.0f || item.startPosition.y > 4.6f)
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Item '{item.itemId}' position {item.startPosition} is outside portrait bounds.");
                        errors++;
                    }

                    if (item.isHiddenStoryItem) continue;
                    draggableCount++;

                    bool hasReachableZone = false;
                    foreach (string zid in item.validZoneIds)
                    {
                        if (zoneIds.Contains(zid))
                        {
                            hasReachableZone = true;
                            break;
                        }
                    }

                    if (!hasReachableZone)
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Item '{item.itemId}' has no matching DropZone in level.zones.");
                        errors++;
                    }
                }

                if (draggableCount == 0)
                {
                    Debug.LogError($"[Validator] {level.levelId}: Has 0 draggable items.");
                    errors++;
                }

                foreach (ClueEntry clue in level.clues)
                {
                    if (!itemIds.Contains(clue.targetItemId))
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Clue '{clue.clueId}' references missing item '{clue.targetItemId}'.");
                        errors++;
                    }
                    if (!zoneIds.Contains(clue.preferredZoneId))
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Clue '{clue.clueId}' references missing zone '{clue.preferredZoneId}'.");
                        errors++;
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log($"[Validator] SUCCESS: All {guids.Length} levels are valid and completable!");
                return true;
            }

            Debug.LogError($"[Validator] FAILED with {errors} error(s).");
            return false;
        }
    }
}
