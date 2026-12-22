using System.Collections.Generic;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using TidyRoom.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Comprehensive Editor validator ensuring:
    /// - Exactly 24 LevelData assets exist and are valid
    /// - Every item has a reachable zone, is inside HUD-safe bounds, and does not overlap another item
    /// - Every clue references valid items and zones
    /// - Saved scenes (00_MainMenu, 01_Gameplay) have zero null/{fileID: 0} level references
    /// </summary>
    public static class TidyRoomLevelValidator
    {
        private const string LevelsFolder = "Assets/_Project/ScriptableObjects/Levels";

        [MenuItem("Tidy Room/Validate All Levels")]
        public static bool ValidateAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
            if (guids.Length != 24)
            {
                Debug.LogError($"[Validator] Expected 24 LevelData assets, found {guids.Length} in {LevelsFolder}.");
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
                List<Vector2> positions = new List<Vector2>();
                int draggableCount = 0;

                foreach (RoomItemData item in level.items)
                {
                    if (!itemIds.Add(item.itemId))
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Duplicate itemId '{item.itemId}'.");
                        errors++;
                    }

                    if (Mathf.Abs(item.startPosition.x) > 2.4f || item.startPosition.y < -3.95f || item.startPosition.y > 3.0f)
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Item '{item.itemId}' position {item.startPosition} is outside HUD-safe bounds.");
                        errors++;
                    }

                    foreach (Vector2 prev in positions)
                    {
                        if (Vector2.Distance(prev, item.startPosition) < 0.35f)
                        {
                            Debug.LogError($"[Validator] {level.levelId}: Item '{item.itemId}' overlaps another item at {item.startPosition}.");
                            errors++;
                            break;
                        }
                    }
                    positions.Add(item.startPosition);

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

            errors += ValidateSceneReferences();

            if (errors == 0)
            {
                Debug.Log($"[Validator] SUCCESS: All {guids.Length} levels and both scenes are valid and completable!");
                return true;
            }

            Debug.LogError($"[Validator] FAILED with {errors} error(s).");
            return false;
        }

        private static int ValidateSceneReferences()
        {
            int errors = 0;

            Scene menuScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_MainMenu.unity", OpenSceneMode.Single);
            if (!menuScene.IsValid())
            {
                Debug.LogError("[Validator] Could not open 00_MainMenu.unity");
                return 1;
            }

            LevelSelectUI ls = Object.FindFirstObjectByType<LevelSelectUI>(FindObjectsInactive.Include);
            errors += CheckSerializedLevelList(ls, "levels", 24, "00_MainMenu -> LevelSelectUI");

            DailyChallengeManager dc = Object.FindFirstObjectByType<DailyChallengeManager>(FindObjectsInactive.Include);
            errors += CheckSerializedLevelList(dc, "challengePool", 24, "00_MainMenu -> DailyChallengeManager");

            Scene playScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_Gameplay.unity", OpenSceneMode.Single);
            if (!playScene.IsValid())
            {
                Debug.LogError("[Validator] Could not open 01_Gameplay.unity");
                return errors + 1;
            }

            LevelManager lm = Object.FindFirstObjectByType<LevelManager>(FindObjectsInactive.Include);
            if (lm == null || lm.currentLevel == null)
            {
                Debug.LogError("[Validator] 01_Gameplay -> LevelManager.currentLevel is null!");
                errors++;
            }

            ResultsUI res = Object.FindFirstObjectByType<ResultsUI>(FindObjectsInactive.Include);
            errors += CheckSerializedLevelList(res, "orderedLevels", 24, "01_Gameplay -> ResultsUI");

            return errors;
        }

        private static int CheckSerializedLevelList(Object target, string fieldName, int expectedCount, string label)
        {
            if (target == null)
            {
                Debug.LogError($"[Validator] Missing component for {label}");
                return 1;
            }

            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null || prop.arraySize != expectedCount)
            {
                Debug.LogError($"[Validator] {label}.{fieldName} expected {expectedCount} items, got {(prop != null ? prop.arraySize : -1)}.");
                return 1;
            }

            int errs = 0;
            for (int i = 0; i < prop.arraySize; i++)
            {
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    Debug.LogError($"[Validator] {label}.{fieldName}[{i}] is null ({{fileID: 0}})!");
                    errs++;
                }
            }
            return errs;
        }
    }
}
