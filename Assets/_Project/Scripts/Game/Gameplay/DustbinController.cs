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

        SpriteRenderer contents;
        public bool HasVisibleTrash => contents && contents.enabled;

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

        readonly System.Collections.Generic.Stack<DraggableItem2D> stored = new();

        public void RegisterTrashAdded(DraggableItem2D source)
        {
            stored.Push(source);
            trashInsideCount++;
            isEmptied=false;
            StartCoroutine(ShowWhenStored(source));
        }

        System.Collections.IEnumerator ShowWhenStored(DraggableItem2D source)
        {
            // A drop commits before the original has finished shrinking.
            if (contents) contents.enabled=false;
            while (stored.Count>0 && stored.Peek()==source && source && source.gameObject.activeSelf)
                yield return null;
            RefreshContents();
        }

        void RefreshContents()
        {
            var source=stored.Count==0 ? null : stored.Peek();
            if (!source || source.gameObject.activeSelf)
            {
                if (contents) contents.enabled=false;
                return;
            }
            var item=source.OriginalArt;
            if (!contents)
            {
                contents=new GameObject("Bin contents").AddComponent<SpriteRenderer>();
                contents.transform.SetParent(transform,false);
                contents.sortingOrder=RoomOrder.Bin-1;
            }
            contents.sprite=item;
            contents.enabled=item;
            if (item)
            {
                Vector2 size=item.bounds.size;
                contents.transform.localScale=Vector3.one*(.48f/Mathf.Max(size.x,size.y));
                contents.transform.localPosition=new Vector3(0,.28f,.01f);
                contents.transform.localRotation=Quaternion.Euler(0,0,-16);
            }

        }

        public void UnregisterTrashAdded()
        {
            if (stored.Count>0) stored.Pop();
            trashInsideCount=stored.Count;
            RefreshContents();
            if (trashInsideCount == 0 && dustbinZone != null)
            {
                dustbinZone.SetHighlight(false);
                if (contents) contents.enabled=false;
            }
        }

        private System.Collections.IEnumerator EmptyMotion()
        {
            yield return new WaitForSeconds(.16f);
            bool puffed=false;
            for (float t=0;t<1;t+=Time.deltaTime*2.5f)
            {
                transform.rotation=Quaternion.Euler(0,0,Mathf.Sin(Mathf.PI*t)*85);
                if (t>.36f && !puffed)
                {
                    Discard();
                    puffed=true;
                }
                yield return null;
            }
            if (!puffed) Discard();
            transform.rotation=Quaternion.identity;
        }

        void Discard()
        {
            stored.Clear();
            if (contents) contents.enabled=false;
            Core.VFX.JuiceEffects.Puff(transform.position+Vector3.left*.29f);
            Core.VFX.JuiceEffects.SpawnSparkles(transform.position,TidyRoom.UI.RoomArt.Gold,5);
        }

        public void Empty()
        {
            if (!NeedsEmptying) return;

            trashInsideCount = 0;
            isEmptied = true;
            if (dustbinZone != null)
            {
                dustbinZone.ClearContents();
            }
            StartCoroutine(EmptyMotion());
            OnEmptied?.Invoke(this);
        }
    }
}
