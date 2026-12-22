using System.Collections.Generic;
using Core.DragDrop;
using TidyRoom.Data;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    public struct LevelScoreResult
    {
        public int accuracyScore;   // 0 - 50
        public int clueMatchScore;  // 0 - 30
        public int styleScore;      // 0 - 20
        public int totalScore;      // 0 - 100
        public int stars;           // 1 - 3
        public int cluesMatched;
        public int totalClues;
    }

    /// <summary>
    /// Scores the player's finished room based on:
    /// - Accuracy (50%): Did items reach valid zones?
    /// - Clue Match (30%): Did items respect the owner's habits?
    /// - Style (20%): Are placed items neatly aligned (close to 0/90/180/270 deg)?
    /// </summary>
    public class ScoringSystem
    {
        public LevelScoreResult Evaluate(
            List<DraggableItem2D> items,
            List<ClueEntry> clues,
            bool hiddenItemFound,
            int mistakes = 0,
            int hintsUsed = 0)
        {
            LevelScoreResult result = new LevelScoreResult();
            int totalItems = items != null ? items.Count : 0;

            if (totalItems == 0)
            {
                return result;
            }

            int placedCount = 0;
            int neatCount = 0;
            Dictionary<string, string> placedZoneByItem = new Dictionary<string, string>();

            foreach (DraggableItem2D item in items)
            {
                if (item == null || !item.IsPlaced) continue;

                placedCount++;
                placedZoneByItem[item.itemId] = item.PlacedZoneId;

                // Check if item rotation is neatly aligned within 15 degrees of a right angle
                float zAngle = Mathf.Abs(item.transform.eulerAngles.z % 90f);
                if (zAngle <= 15f || zAngle >= 75f)
                {
                    neatCount++;
                }
            }

            // Accuracy (0-50)
            result.accuracyScore = Mathf.RoundToInt((placedCount / (float)totalItems) * 50f);

            // Clue Match (0-30)
            int totalClues = clues != null ? clues.Count : 0;
            int matchedClues = 0;

            if (totalClues > 0)
            {
                foreach (ClueEntry clue in clues)
                {
                    if (placedZoneByItem.TryGetValue(clue.targetItemId, out string zoneId) &&
                        zoneId == clue.preferredZoneId)
                    {
                        matchedClues++;
                    }
                }
                result.clueMatchScore = Mathf.RoundToInt((matchedClues / (float)totalClues) * 30f);
            }
            else
            {
                result.clueMatchScore = 30;
            }

            // Style (0-20)
            result.styleScore = Mathf.RoundToInt((neatCount / (float)totalItems) * 20f);

            result.cluesMatched = matchedClues;
            result.totalClues = totalClues;
            result.totalScore = Mathf.Clamp(result.accuracyScore + result.clueMatchScore + result.styleScore, 0, 100);

            // Star thresholds per GAME_SPEC.md:
            // 3 = at most 1 mistake and no hint; 2 = at most 4 mistakes; otherwise 1.
            if (mistakes <= 1 && hintsUsed == 0)
            {
                result.stars = 3;
            }
            else if (mistakes <= 4)
            {
                result.stars = 2;
            }
            else
            {
                result.stars = 1;
            }

            return result;
        }
    }
}
