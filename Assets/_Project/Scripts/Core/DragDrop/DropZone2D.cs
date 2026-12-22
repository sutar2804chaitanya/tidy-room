using System.Collections.Generic;
using UnityEngine;

namespace Core.DragDrop
{
    /// <summary>
    /// Reusable 2D target zone with multi-slot offsets so multiple items
    /// placed in the same zone sit naturally side-by-side without overlapping.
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

        private readonly List<Vector3> occupiedSlots = new List<Vector3>();
        private Vector2 zoneSize = new Vector2(1.8f, 1.4f);

        private void Awake()
        {
            if (zoneRenderer == null)
            {
                zoneRenderer = GetComponent<SpriteRenderer>();
            }
            SetHighlight(false);
        }

        public void Configure(string id, string displayLabel, Vector2 size, Color baseColor, SpriteRenderer rendererRef, float idleAlpha = 0.02f)
        {
            zoneId = id;
            label = displayLabel;
            zoneSize = size;
            idleColor = new Color(baseColor.r, baseColor.g, baseColor.b, idleAlpha);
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
            int idx = occupiedSlots.Count;
            Vector2 offset = ComputeSlotOffset(idx);
            Vector3 pos = new Vector3(transform.position.x + offset.x, transform.position.y + offset.y, targetZ);
            occupiedSlots.Add(pos);
            return pos;
        }

        public void ReleaseSlot(Vector3 worldPos)
        {
            for (int i = occupiedSlots.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(occupiedSlots[i], worldPos) < 0.05f)
                {
                    occupiedSlots.RemoveAt(i);
                    return;
                }
            }
        }

        private Vector2 ComputeSlotOffset(int index)
        {
            if (index == 0) return Vector2.zero;

            float halfX = Mathf.Max(0.25f, zoneSize.x * 0.24f);
            float halfY = Mathf.Max(0.20f, zoneSize.y * 0.22f);

            Vector2[] pattern =
            {
                Vector2.zero,
                new Vector2(-halfX, halfY * 0.4f),
                new Vector2(halfX, halfY * 0.4f),
                new Vector2(-halfX, -halfY * 0.6f),
                new Vector2(halfX, -halfY * 0.6f),
                new Vector2(0f, halfY),
                new Vector2(0f, -halfY),
                new Vector2(-halfX * 1.2f, 0f),
                new Vector2(halfX * 1.2f, 0f)
            };

            if (index < pattern.Length) return pattern[index];
            float angle = index * 2.39996f;
            float r = 0.25f * Mathf.Sqrt(index);
            return new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
        }

        public bool IsWithinSnapRadius(Vector2 worldPos)
        {
            return Vector2.Distance(transform.position, worldPos) <= snapRadius;
        }
    }
}
