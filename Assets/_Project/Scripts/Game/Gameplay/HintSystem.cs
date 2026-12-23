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
        private IAnalyticsService analyticsService;
        private string currentLevelId;
        private List<DropZone2D> zones;
        private DropZone2D highlighted;

        public void ClearHint()
        {
            if (highlighted) highlighted.Finish();
            highlighted=null;
        }

        public void Initialize(string levelId, IAnalyticsService analytics, List<DropZone2D> targets)
        {
            zones = targets;
            currentLevelId = levelId;
            analyticsService = analytics;
        }

        public void RequestHint(DraggableItem2D item, Action<string> onHintText)
        {
            if (!item || item.IsPlaced || zones==null) return;
            string id=item.SuggestedZoneId ?? item.validZoneIds[0];
            foreach (var zone in zones)
            {
                if (zone.zoneId!=id) continue;
                analyticsService?.LogHintUsed(currentLevelId);
                ClearHint();
                highlighted=zone;
                var point=zone.Aim(item,out string target);
                zone.HintGlow(point);
                onHintText?.Invoke($"Drag {item.displayName} to the {target}.");
                return;
            }
        }
    }
}
