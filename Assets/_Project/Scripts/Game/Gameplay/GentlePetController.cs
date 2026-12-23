using System.Collections.Generic;
using Core.DragDrop;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Optional gentle pet behavior:
    /// Occasionally nudges ONE unplaced item slightly so the room feels alive.
    /// Never breaks placed items and can be turned OFF at any time via ProgressionManager.
    /// </summary>
    public class GentlePetController : MonoBehaviour
    {
        [SerializeField] private float minNudgeDelaySeconds = 25f;
        [SerializeField] private float maxNudgeDelaySeconds = 45f;
        [SerializeField] private bool petEnabled = true;

        private float nextNudgeTime;
        private List<DraggableItem2D> trackedItems = new List<DraggableItem2D>();

        public void Initialize(List<DraggableItem2D> items)
        {
            trackedItems = items ?? new List<DraggableItem2D>();
            if (ProgressionManager.Instance != null)
            {
                petEnabled = ProgressionManager.Instance.Data.petEnabled;
            }
            ScheduleNextNudge();
        }

        public void SetEnabled(bool enabled)
        {
            petEnabled = enabled;
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.SetPetEnabled(enabled);
            }
        }

        private void Update()
        {
            if (!petEnabled || trackedItems.Count == 0) return;

            if (Time.time >= nextNudgeTime)
            {
                TryGentleNudge();
                ScheduleNextNudge();
            }
        }

        private void TryGentleNudge()
        {
            if (DraggableItem2D.InputLocked || Core.CameraTools.CameraController2D.IsDraggingItem) return;
            DraggableItem2D target=null;
            int count=0;
            foreach(var item in trackedItems)
            {
                if (!item || !item.isActiveAndEnabled || item.IsPlaced) continue;
                if (Random.Range(0,++count)==0) target=item;
            }
            if (target) target.WiggleHint();
        }

        private void ScheduleNextNudge()
        {
            nextNudgeTime = Time.time + Random.Range(minNudgeDelaySeconds, maxNudgeDelaySeconds);
        }
    }
}
