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
            List<DraggableItem2D> unplaced = trackedItems.FindAll(i => i != null && !i.IsPlaced);
            if (unplaced.Count == 0) return;

            DraggableItem2D target = unplaced[Random.Range(0, unplaced.Count)];

            if (!target.isActiveAndEnabled || Core.DragDrop.DraggableItem2D.InputLocked) return;
            target.WiggleHint();

            Debug.Log($"[Pet] Gently nudged '{target.displayName}'!");
        }

        private void ScheduleNextNudge()
        {
            nextNudgeTime = Time.time + Random.Range(minNudgeDelaySeconds, maxNudgeDelaySeconds);
        }
    }
}
