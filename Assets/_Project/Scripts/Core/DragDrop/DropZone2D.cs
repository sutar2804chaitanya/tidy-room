using System.Collections.Generic;
using TidyRoom.Data;
using UnityEngine;

namespace Core.DragDrop
{
    /// <summary>
    /// Reusable 2D target zone supporting three realistic behaviors:
    /// - Surface (bed, desk, table, sofa): items rest visibly on top
    /// - Shelf (bookshelf, racks): items snap upright into neat grid slots
    /// - Container (wardrobe, fridge, toy box, dustbin, cabinet): door pulses, item shrinks inside, counter updates
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DropZone2D : MonoBehaviour
    {
        [Header("Zone Settings")]
        public string zoneId;
        public string label;
        public float snapRadius = 1.6f;
        public ZoneBehavior behavior = ZoneBehavior.Surface;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer zoneRenderer;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.0f);
        [SerializeField] private Color highlightColor = new Color(0.45f, 0.90f, 0.55f, 0.45f);

        public int StoredCount { get; private set; }

        private readonly List<Vector3> occupiedSlots = new List<Vector3>();
        private Vector2 zoneSize = new Vector2(1.8f, 1.4f);
        private Vector3 baseScale = Vector3.one;
        private TextMesh counterText;

        private void Awake()
        {
            if (zoneRenderer == null)
            {
                zoneRenderer = GetComponent<SpriteRenderer>();
            }
            baseScale = transform.localScale;
            SetHighlight(false);
        }

        public void Configure(string id, string displayLabel, Vector2 size, Color baseColor, SpriteRenderer rendererRef, float idleAlpha = 0.02f, ZoneBehavior zoneBehavior = ZoneBehavior.Surface)
        {
            zoneId = id;
            label = displayLabel;
            zoneSize = size;
            behavior = zoneBehavior;
            idleColor = new Color(baseColor.r, baseColor.g, baseColor.b, idleAlpha);
            highlightColor = new Color(0.35f, 0.92f, 0.48f, 0.45f);
            zoneRenderer = rendererRef;
            transform.localScale = new Vector3(size.x, size.y, 1f);
            baseScale = transform.localScale;
            SetHighlight(false);

            if (behavior == ZoneBehavior.Container)
            {
                EnsureCounterLabel();
            }
        }

        public void SetHighlight(bool highlighted)
        {
            if (zoneRenderer != null)
            {
                zoneRenderer.color = highlighted ? highlightColor : idleColor;
            }
        }

        public void PulseOpenClose()
        {
            if (!gameObject.activeInHierarchy) return;
            StopCoroutine(nameof(PulseRoutine));
            StartCoroutine(nameof(PulseRoutine));
        }

        private System.Collections.IEnumerator PulseRoutine()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 5f;
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                transform.localScale = baseScale * s;
                yield return null;
            }
            transform.localScale = baseScale;
        }

        public Vector3 GetSnapPosition(float targetZ)
        {
            if (behavior == ZoneBehavior.Container)
            {
                StoredCount++;
                UpdateCounterLabel();
                PulseOpenClose();
                return new Vector3(transform.position.x, transform.position.y, targetZ);
            }

            int idx = occupiedSlots.Count;
            Vector2 offset = behavior == ZoneBehavior.Shelf ? ComputeShelfSlotOffset(idx) : ComputeSurfaceSlotOffset(idx);
            Vector3 pos = new Vector3(transform.position.x + offset.x, transform.position.y + offset.y, targetZ);
            occupiedSlots.Add(pos);
            return pos;
        }

        public void ReleaseSlot(Vector3 worldPos)
        {
            if (behavior == ZoneBehavior.Container)
            {
                StoredCount = Mathf.Max(0, StoredCount - 1);
                UpdateCounterLabel();
                return;
            }

            for (int i = occupiedSlots.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(occupiedSlots[i], worldPos) < 0.05f)
                {
                    occupiedSlots.RemoveAt(i);
                    return;
                }
            }
        }

        private Vector2 ComputeShelfSlotOffset(int index)
        {
            // Neat upright grid inside the bookshelf/rack
            int cols = 3;
            int col = index % cols;
            int row = index / cols;
            float spacingX = Mathf.Max(0.28f, zoneSize.x * 0.28f);
            float spacingY = Mathf.Max(0.32f, zoneSize.y * 0.26f);
            float x = (col - 1) * spacingX;
            float y = (1 - row) * spacingY * 0.7f;
            return new Vector2(x, y);
        }

        private Vector2 ComputeSurfaceSlotOffset(int index)
        {
            if (index == 0) return Vector2.zero;
            float halfX = Mathf.Max(0.25f, zoneSize.x * 0.24f);
            float halfY = Mathf.Max(0.20f, zoneSize.y * 0.22f);

            Vector2[] pattern =
            {
                Vector2.zero,
                new Vector2(-halfX, halfY * 0.35f),
                new Vector2(halfX, halfY * 0.35f),
                new Vector2(-halfX, -halfY * 0.5f),
                new Vector2(halfX, -halfY * 0.5f),
                new Vector2(0f, halfY * 0.75f),
                new Vector2(0f, -halfY * 0.75f)
            };

            if (index < pattern.Length) return pattern[index];
            float angle = index * 2.39996f;
            float r = 0.22f * Mathf.Sqrt(index);
            return new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
        }

        private void EnsureCounterLabel()
        {
            if (counterText != null) return;
            GameObject go = new GameObject("CounterBadge");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -0.45f, -0.3f);
            go.transform.localScale = new Vector3(
                1f / Mathf.Max(0.1f, transform.localScale.x),
                1f / Mathf.Max(0.1f, transform.localScale.y),
                1f
            );
            counterText = go.AddComponent<TextMesh>();
            counterText.fontSize = 36;
            counterText.characterSize = 0.12f;
            counterText.anchor = TextAnchor.MiddleCenter;
            counterText.alignment = TextAlignment.Center;
            counterText.color = new Color(0.22f, 0.16f, 0.12f);
            UpdateCounterLabel();
        }

        private void UpdateCounterLabel()
        {
            if (counterText == null) return;
            counterText.text = StoredCount > 0 ? $"{StoredCount}" : "";
        }

        public bool IsWithinSnapRadius(Vector2 worldPos)
        {
            return Vector2.Distance(transform.position, worldPos) <= snapRadius;
        }
    }
}
