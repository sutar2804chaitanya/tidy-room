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

        private void OnMouseDown()
        {
            if (IsFound || Core.DragDrop.DraggableItem2D.InputLocked) return;
            IsFound = true;
            OnFound?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
