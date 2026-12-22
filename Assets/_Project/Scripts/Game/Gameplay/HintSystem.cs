using System;
using System.Collections.Generic;
using Core.DragDrop;
using Core.Services;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Provides gentle hints by highlighting one unplaced item and its valid zone.
    /// The caller checks and charges the coin cost before requesting a hint.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        public int FreeHintsRemaining { get; private set; } = 1;

        private IAdsService adsService;
        private IAnalyticsService analyticsService;
        private string currentLevelId;

        public void Initialize(string levelId, IAdsService ads, IAnalyticsService analytics, int freeHints = 1)
        {
            currentLevelId = levelId;
            adsService = ads;
            analyticsService = analytics;
            FreeHintsRemaining = freeHints;
        }

        public void RequestHint(List<DraggableItem2D> items, Action<string> onHintText)
        {
            TriggerHint(items,onHintText);
        }
        private void TriggerHint(List<DraggableItem2D> items, Action<string> onHintText)
        {
            analyticsService?.LogHintUsed(currentLevelId);

            foreach (DraggableItem2D item in items)
            {
                if (item == null || !item.isActiveAndEnabled || item.IsPlaced || item.validZoneIds.Count == 0) continue;

                string targetZoneId = item.validZoneIds[0];
                HighlightZone(targetZoneId);
                onHintText?.Invoke($"Hint: Try placing '{item.displayName}' in '{targetZoneId}'.");
                return;
            }

            onHintText?.Invoke("Everything is already tidy!");
        }

        private void HighlightZone(string zoneId)
        {
            DropZone2D[] zones = FindObjectsByType<DropZone2D>(FindObjectsSortMode.None);
            foreach (DropZone2D zone in zones)
            {
                if (zone.zoneId == zoneId)
                {
                    zone.SetHighlight(true);
                    break;
                }
            }
        }
    }
}
