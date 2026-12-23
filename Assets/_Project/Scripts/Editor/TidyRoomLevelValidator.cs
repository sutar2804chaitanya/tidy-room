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
            var roomIds=new HashSet<string>();
            var memories=new HashSet<Sprite>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (!level || !level.backgroundClean || !level.backgroundMessy || !roomIds.Add(level.levelId) ||
                    string.IsNullOrWhiteSpace(level.chapterStory) || !level.chapterStory.Contains(level.characterName))
                {
                    Debug.LogError($"[Validator] Incomplete room art, story or duplicate ID at {path}.");
                    errors++;
                    continue;
                }
                var memory=level.items.Find(i=>i.isHiddenStoryItem);
                if(memory==null || !memory.sprite || !memories.Add(memory.sprite) || string.IsNullOrWhiteSpace(memory.storySnippet))
                {
                    Debug.LogError($"[Validator] Missing or repeated keepsake in {path}.");
                    errors++;
                }

                HashSet<string> zoneIds = new HashSet<string>();
                foreach (DropZoneData z in level.zones)
                {
                    if (string.IsNullOrEmpty(z.zoneId) || !zoneIds.Add(z.zoneId) || z.size.x<=0 || z.size.y<=0)
                    {
                        Debug.LogError($"[Validator] {path} invalid or duplicate target {z.zoneId}",level);
                        errors++;
                    }
                    if(!level.items.Exists(p=>p.validZoneIds.Contains(z.zoneId))) continue;
                    var surface=Core.DragDrop.PlacementGeometry.Lookup(level.number,z.zoneId);
                    if(surface==null)
                    {
                        Debug.LogError($"[Validator] {path} missing support metadata for {z.zoneId}",level);
                        errors++;
                        continue;
                    }
                    int count=0;
                    foreach(var line in surface.lines)
                    {
                        if(line.count<1 || line.endX<=line.x || line.clearance<=0 || line.depth<=Core.DragDrop.RoomOrder.Bin || line.depth>=Core.DragDrop.RoomOrder.Stains)
                        {
                            Debug.LogError($"[Validator] {path} invalid support line for {z.zoneId}",level);
                            errors++;
                        }
                        count+=line.count;
                    }
                    foreach(var piece in level.items)
                    {
                        if(count==0 || !piece.validZoneIds.Contains(z.zoneId) || !piece.sprite) continue;
                        var size=Core.DragDrop.PlacementGeometry.SizeFor(piece.sprite.name);
                        if(size==null || size.minimum<=0 || size.target<size.minimum ||
                            !System.Array.Exists(surface.lines,l=>l.Allows(piece.sprite.name)))
                        {
                            Debug.LogError($"[Validator] {path} no suitable size or support for {piece.itemId} ({piece.sprite.name}) on {z.zoneId}",level);
                            errors++;
                        }
                    }
                    if(count!=z.customSlots.Count || !System.Enum.TryParse<Core.DragDrop.SupportKind>(surface.kind,out var kind) ||
                        (kind==Core.DragDrop.SupportKind.Container)!=(z.behavior==ZoneBehavior.Container))
                    {
                        Debug.LogError($"[Validator] {path} inconsistent support geometry for {z.zoneId}",level);
                        errors++;
                    }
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
                    if (!item.sprite)
                    {
                        Debug.LogError($"[Validator] {level.levelId} lacks art for {item.itemId}.");
                        errors++;
                    }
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
                        var support=Core.DragDrop.PlacementGeometry.Lookup(level.number,zid);
                        if (zoneIds.Contains(zid) && support!=null && support.Allows(item.category))
                        {
                            hasReachableZone = true;
                        }
                        else
                        {
                            Debug.LogError($"[Validator] {path} {item.itemId} cannot use {zid} as {item.category}",level);
                            errors++;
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
                    if (!zoneIds.Contains(clue.preferredZoneId) ||
                        !level.items.Exists(item=>item.itemId==clue.targetItemId && item.validZoneIds.Contains(clue.preferredZoneId)))
                    {
                        Debug.LogError($"[Validator] {level.levelId}: Clue '{clue.clueId}' references missing zone '{clue.preferredZoneId}'.");
                        errors++;
                    }
                }
            }

            errors += ValidateSceneReferences();

            if (errors == 0)
            {
                Debug.Log($"[Validator] SUCCESS: All {guids.Length} level definitions and both saved scene references passed.");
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

            LevelSelectUI ls = Object.FindAnyObjectByType<LevelSelectUI>(FindObjectsInactive.Include);
            errors += CheckSerializedLevelList(ls, "levels", 24, "00_MainMenu -> LevelSelectUI");

            DailyChallengeManager dc = Object.FindAnyObjectByType<DailyChallengeManager>(FindObjectsInactive.Include);
            errors += CheckSerializedLevelList(dc, "challengePool", 24, "00_MainMenu -> DailyChallengeManager");

            Scene playScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_Gameplay.unity", OpenSceneMode.Single);
            if (!playScene.IsValid())
            {
                Debug.LogError("[Validator] Could not open 01_Gameplay.unity");
                return errors + 1;
            }

            LevelManager lm = Object.FindAnyObjectByType<LevelManager>(FindObjectsInactive.Include);
            if (lm == null || lm.currentLevel == null)
            {
                Debug.LogError("[Validator] 01_Gameplay -> LevelManager.currentLevel is null!");
                errors++;
            }

            ResultsUI res = Object.FindAnyObjectByType<ResultsUI>(FindObjectsInactive.Include);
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
