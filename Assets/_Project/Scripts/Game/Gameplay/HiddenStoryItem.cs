using System;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Clickable hidden story object (e.g., a concert ticket under a pillow).
    /// Tapping it unlocks the character's story snippet.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HiddenStoryItem : MonoBehaviour
    {
        public string storyId;
        [TextArea(1, 3)]
        public string storySnippet;

        public bool IsFound { get; private set; }
        public event Action<HiddenStoryItem> OnFound;

        public void Configure(string id, string snippet)
        {
            storyId = id;
            storySnippet = snippet;
        }

        private Camera view;
        private Collider2D hitBox;

        private void Awake()
        {
            view=Camera.main;
            hitBox=GetComponent<Collider2D>();
        }

        private void Update()
        {
            if (Input.touchCount>0)
            {
                var touch=Input.GetTouch(0);
                if (touch.phase==TouchPhase.Began) TryFindAt(touch.position);
            }
            else if (Input.GetMouseButtonDown(0)) TryFindAt(Input.mousePosition);
        }

        public bool TryFindAt(Vector2 point)
        {
            if (IsFound || !isActiveAndEnabled || !view || !hitBox || !hitBox.enabled ||
                Core.DragDrop.DraggableItem2D.InputLocked || Core.CameraTools.CameraController2D.IsDraggingItem)
                return false;
            var screen=new Vector3(point.x,point.y,transform.position.z-view.transform.position.z);
            if (!hitBox.OverlapPoint(view.ScreenToWorldPoint(screen))) return false;
            IsFound = true;
            OnFound?.Invoke(this);
            gameObject.SetActive(false);
            return true;
        }
    }
}
