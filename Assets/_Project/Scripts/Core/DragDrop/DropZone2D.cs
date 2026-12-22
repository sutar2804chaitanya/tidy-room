using UnityEngine;

namespace Core.DragDrop
{
    /// <summary>
    /// Reusable 2D target zone where draggable items can snap into place.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DropZone2D : MonoBehaviour
    {
        [Header("Zone Settings")]
        public string zoneId;
        public string label;
        public float snapRadius = 1.6f;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer zoneRenderer;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.0f);
        [SerializeField] private Color highlightColor = new Color(0.45f, 0.90f, 0.55f, 0.45f);

        private void Awake()
        {
            if (zoneRenderer == null)
            {
                zoneRenderer = GetComponent<SpriteRenderer>();
            }
            SetHighlight(false);
        }

        public void Configure(string id, string displayLabel, Vector2 size, Color baseColor, SpriteRenderer rendererRef)
        {
            zoneId = id;
            label = displayLabel;
            idleColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.04f);
            highlightColor = new Color(0.35f, 0.92f, 0.48f, 0.45f);
            zoneRenderer = rendererRef;
            transform.localScale = new Vector3(size.x, size.y, 1f);
            SetHighlight(false);
        }

        public void SetHighlight(bool highlighted)
        {
            if (zoneRenderer != null)
            {
                zoneRenderer.color = highlighted ? highlightColor : idleColor;
            }
        }

        public Vector3 GetSnapPosition(float targetZ)
        {
            return new Vector3(transform.position.x, transform.position.y, targetZ);
        }

        public bool IsWithinSnapRadius(Vector2 worldPos)
        {
            return Vector2.Distance(transform.position, worldPos) <= snapRadius;
        }
    }
}
