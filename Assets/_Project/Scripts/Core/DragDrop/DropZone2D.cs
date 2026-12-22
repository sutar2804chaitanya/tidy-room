using System.Collections.Generic;
using TidyRoom.Data;
using UnityEngine;

namespace Core.DragDrop
{
    public struct SlotPlacement
    {
        public Vector3 worldPosition;
        public float scaleMultiplier;
        public float rotationZ;
        public int sortingOrder;
    }

    /// <summary>
    /// Reusable 2D target zone supporting exact per-level shelf slots (ZoneSlotData)
    /// plus Container (shrink inside, counter) and Surface behaviors.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DropZone2D : MonoBehaviour
    {
        [Header("Zone Settings")]
        public string zoneId;
        public string label;
        public float snapRadius = 1.6f;
        public ZoneBehavior behavior = ZoneBehavior.Surface;
        public List<ZoneSlotData> customSlots = new List<ZoneSlotData>();

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer zoneRenderer;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.0f);
        private SpriteRenderer glow;
        private bool targeted, hint;

        public int StoredCount { get; private set; }

        private readonly List<Vector3> occupiedSlots = new List<Vector3>();
        private Vector2 zoneSize = new Vector2(1.8f, 1.4f);
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            if (zoneRenderer == null)
            {
                zoneRenderer = GetComponent<SpriteRenderer>();
            }
            baseScale = transform.localScale;
            SetHighlight(false);
        }

        public void Configure(
            string id,
            string displayLabel,
            Vector2 size,
            Color baseColor,
            SpriteRenderer rendererRef,
            float idleAlpha = 0.02f,
            ZoneBehavior zoneBehavior = ZoneBehavior.Surface,
            List<ZoneSlotData> slots = null)
        {
            zoneId = id;
            label = displayLabel;
            zoneSize = size;
            behavior = zoneBehavior;
            customSlots = slots != null ? new List<ZoneSlotData>(slots) : new List<ZoneSlotData>();
            idleColor = new Color(baseColor.r, baseColor.g, baseColor.b, idleAlpha);
            zoneRenderer = rendererRef;
            var bounds = rendererRef.sprite.bounds.size;
            transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
            baseScale = transform.localScale;
            zoneRenderer.color = idleColor;
            zoneRenderer.enabled = idleAlpha > 0;
            glow = new GameObject("Target glow").AddComponent<SpriteRenderer>();
            glow.sprite = TidyRoom.UI.RoomSprites.Halo;
            glow.transform.SetParent(transform,false);
            glow.transform.localScale = new Vector3((size.x+1.12f)/baseScale.x, (size.y+1.02f)/baseScale.y,1);
            glow.sortingOrder=1;
            glow.color=new Color(.53f,1f,.65f,.82f);
            SetHighlight(false);
        }

        public bool IsHighlighted => glow && glow.enabled;
        public void SetHighlight(bool highlighted)
        {
            targeted = highlighted;
            if (glow) glow.enabled = targeted || hint;
        }

        public void HintGlow()
        {
            StopCoroutine(nameof(ShowHint));
            StartCoroutine(nameof(ShowHint));
        }

        System.Collections.IEnumerator ShowHint()
        {
            hint=true;
            SetHighlight(targeted);
            yield return new WaitForSeconds(2.4f);
            hint=false;
            SetHighlight(targeted);
        }

        public void Finish()
        {
            hint=false;
            SetHighlight(false);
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

        public SlotPlacement GetSlotPlacement(float targetZ)
        {
            if (behavior == ZoneBehavior.Container)
            {
                StoredCount++;
                PulseOpenClose();
                return new SlotPlacement
                {
                    worldPosition = new Vector3(transform.position.x, transform.position.y, targetZ),
                    scaleMultiplier = 0.0f,
                    rotationZ = 0f,
                    sortingOrder = 1
                };
            }

            int idx = occupiedSlots.Count;
            if (customSlots != null && customSlots.Count > 0)
            {
                ZoneSlotData s = customSlots[idx % customSlots.Count];
                Vector3 wp = new Vector3(transform.position.x + s.localOffset.x, transform.position.y + s.localOffset.y, targetZ);
                occupiedSlots.Add(wp);
                return new SlotPlacement
                {
                    worldPosition = wp,
                    scaleMultiplier = s.scaleMultiplier,
                    rotationZ = s.rotationZ,
                    sortingOrder = s.sortingOrder
                };
            }

            Vector2 offset = behavior == ZoneBehavior.Shelf ? ComputeShelfSlotOffset(idx) : ComputeSurfaceSlotOffset(idx);
            Vector3 pos = new Vector3(transform.position.x + offset.x, transform.position.y + offset.y, targetZ);
            occupiedSlots.Add(pos);
            return new SlotPlacement
            {
                worldPosition = pos,
                scaleMultiplier = behavior == ZoneBehavior.Shelf ? 0.58f : 0.90f,
                rotationZ = 0f,
                sortingOrder = behavior == ZoneBehavior.Shelf ? 4 + idx : 10 + idx
            };
        }

        public Vector3 GetSnapPosition(float targetZ)
        {
            return GetSlotPlacement(targetZ).worldPosition;
        }

        public void ReleaseSlot(Vector3 worldPos)
        {
            if (behavior == ZoneBehavior.Container)
            {
                StoredCount = Mathf.Max(0, StoredCount - 1);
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
            // Keep strictly inside the shelf bounds (never negative past the frame edge)
            int cols = 2;
            int col = index % cols;
            int row = index / cols;
            float dx = zoneSize.x * 0.22f;
            float dy = zoneSize.y * 0.22f;
            float x = (col == 0 ? -dx : dx) * 0.65f;
            float y = dy - row * dy * 0.9f;
            return new Vector2(x, y);
        }

        private Vector2 ComputeSurfaceSlotOffset(int index)
        {
            if (index == 0) return Vector2.zero;
            float halfX = Mathf.Max(0.25f, zoneSize.x * 0.22f);
            float halfY = Mathf.Max(0.20f, zoneSize.y * 0.20f);

            Vector2[] pattern =
            {
                Vector2.zero,
                new Vector2(-halfX, halfY * 0.35f),
                new Vector2(halfX, halfY * 0.35f),
                new Vector2(-halfX, -halfY * 0.5f),
                new Vector2(halfX, -halfY * 0.5f),
                new Vector2(0f, halfY * 0.7f),
                new Vector2(0f, -halfY * 0.7f)
            };

            if (index < pattern.Length) return pattern[index];
            float angle = index * 2.39996f;
            float r = 0.20f * Mathf.Sqrt(index);
            return new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
        }

        public bool IsWithinSnapRadius(Vector2 worldPos)
        {
            Vector2 d=worldPos-(Vector2)transform.position;
            float x = Mathf.Max(.57f,Mathf.Min(snapRadius,zoneSize.x*.5f+.2f));
            float y = Mathf.Max(.55f,Mathf.Min(snapRadius,zoneSize.y*.5f+.18f));
            return Mathf.Abs(d.x)<=x && Mathf.Abs(d.y)<=y;
        }
    }
}
