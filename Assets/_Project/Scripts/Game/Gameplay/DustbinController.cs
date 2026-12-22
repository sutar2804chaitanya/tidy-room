using System;
using Core.DragDrop;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Handles emptying a dustbin after trash items are placed in it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DustbinController : MonoBehaviour
    {
        [SerializeField] private DropZone2D dustbinZone;
        [SerializeField] private int trashInsideCount;
        [SerializeField] private bool isEmptied;

        public bool NeedsEmptying => trashInsideCount > 0 && !isEmptied;
        public bool IsEmptied => isEmptied;

        public event Action<DustbinController> OnEmptied;

        private void Awake()
        {
            if (dustbinZone == null)
            {
                dustbinZone = GetComponent<DropZone2D>();
            }
        }

        public void RegisterTrashAdded()
        {
            trashInsideCount++;
            isEmptied = false;
        }

        public void UnregisterTrashAdded()
        {
            trashInsideCount = Mathf.Max(0, trashInsideCount - 1);
            if (trashInsideCount == 0 && dustbinZone != null)
            {
                dustbinZone.SetHighlight(false);
            }
        }

        private System.Collections.IEnumerator EmptyMotion()
        {
            yield return new WaitForSeconds(.16f);
            Core.VFX.JuiceEffects.Puff(transform.position+Vector3.up*.25f);
            for (float t = 0; t < 1; t += Time.deltaTime * 2.6f)
            {
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Mathf.PI * t) * 85);
                yield return null;
            }
            transform.rotation = Quaternion.identity;
        }

        public void Empty()
        {
            if (!NeedsEmptying) return;

            trashInsideCount = 0;
            isEmptied = true;
            if (dustbinZone != null)
            {
                dustbinZone.SetHighlight(false);
            }
            StartCoroutine(EmptyMotion());
            OnEmptied?.Invoke(this);
        }
    }
}
