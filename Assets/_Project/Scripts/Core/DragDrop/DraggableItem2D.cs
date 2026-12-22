using System;
using System.Collections;
using System.Collections.Generic;
using Core.CameraTools;
using Core.Services;
using TidyRoom.Data;
using UnityEngine;

namespace Core.DragDrop
{
    /// <summary>
    /// Reusable 2D drag, drop, snap, and rotate component.
    /// Works with both mouse (Editor) and touch (Android).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DraggableItem2D : MonoBehaviour
    {
        public string itemId;
        public string displayName;
        public bool allowRotation = true;
        public List<string> validZoneIds = new List<string>();

        public bool IsPlaced { get; private set; }
        public string PlacedZoneId { get; private set; }
        public DropZone2D PlacedZone { get; private set; }
        public Vector3 PlacedPosition { get; private set; }
        public static bool InputLocked { get; set; }

        public event Action<DraggableItem2D> OnSelected;
        public event Action<DraggableItem2D, DropZone2D> OnPlaced;
        public event Action<DraggableItem2D> OnRejected;

        private Camera mainCamera;
        private Vector3 homePosition;
        private Vector3 dragOffset;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private bool isDragging;
        private SpriteRenderer spriteRenderer;
        private int baseSortingOrder;
        private DropZone2D activeHighlightedZone;

        private void Awake()
        {
            mainCamera = Camera.main;
            homePosition = transform.position;
            baseScale = transform.localScale;
            baseRotation = transform.rotation;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                baseSortingOrder = spriteRenderer.sortingOrder;
            }
        }

        public void Initialize(string id, string label, List<string> acceptedZones, bool canRotate)
        {
            itemId = id;
            displayName = label;
            validZoneIds = acceptedZones ?? new List<string>();
            allowRotation = canRotate;
            homePosition = transform.position;
            baseScale = transform.localScale;
            baseRotation = transform.rotation;
        }

        public void WiggleHint()
        {
            if (IsPlaced || isDragging || !gameObject.activeInHierarchy) return;
            StopCoroutine(nameof(WiggleRoutine));
            StartCoroutine(nameof(WiggleRoutine));
        }

        private IEnumerator WiggleRoutine()
        {
            Quaternion startRot = transform.rotation;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 2.5f;
                float angle = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * 12f;
                transform.rotation = startRot * Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            transform.rotation = startRot;
        }

        public void Rotate90()
        {
            if (!allowRotation || IsPlaced) return;
            transform.Rotate(0f, 0f, -90f);
        }

        private void OnMouseDown()
        {
            if (IsPlaced || InputLocked) return;
            if (mainCamera == null) mainCamera = Camera.main;

            isDragging = true;
            CameraController2D.IsDraggingItem = true;
            Vector3 pointerWorld = GetPointerWorldPosition();
            dragOffset = transform.position - pointerWorld;

            // Lift feedback (scale 1.15, slight tilt) + subtle haptic
            StopAllCoroutines();
            transform.localScale = baseScale * 1.15f;
            transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, -6f);
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = baseSortingOrder + 20;
            }
            HapticManager.LightImpact();

            OnSelected?.Invoke(this);
        }

        private void OnMouseDrag()
        {
            if (!isDragging || IsPlaced) return;
            Vector3 pointerWorld = GetPointerWorldPosition();
            Vector3 target = pointerWorld + dragOffset;
            target.z = transform.position.z;
            transform.position = target;

            UpdateZoneHighlight();
        }

        private void OnMouseUp()
        {
            if (!isDragging || IsPlaced) return;
            isDragging = false;
            CameraController2D.IsDraggingItem = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = baseSortingOrder;
            }

            ClearZoneHighlight();

            DropZone2D matchedZone = FindBestValidZone();
            if (matchedZone != null)
            {
                IsPlaced = true;
                PlacedZone = matchedZone;
                PlacedZoneId = matchedZone.zoneId;
                SlotPlacement slot = matchedZone.GetSlotPlacement(transform.position.z);
                PlacedPosition = slot.worldPosition;
                HapticManager.LightImpact();

                if (spriteRenderer != null)
                {
                    spriteRenderer.sortingOrder = slot.sortingOrder;
                }

                if (matchedZone.behavior == ZoneBehavior.Container)
                {
                    StartCoroutine(AnimateShrinkIntoContainer(PlacedPosition));
                }
                else
                {
                    transform.rotation = Quaternion.Euler(0f, 0f, slot.rotationZ);
                    StartCoroutine(AnimateSnap(PlacedPosition, slot.scaleMultiplier));
                }

                OnPlaced?.Invoke(this, matchedZone);
            }
            else
            {
                StartCoroutine(AnimateReject());
                OnRejected?.Invoke(this);
            }
        }

        public void UndoPlacement()
        {
            if (!IsPlaced) return;
            if (PlacedZone != null)
            {
                PlacedZone.ReleaseSlot(PlacedPosition);
            }
            IsPlaced = false;
            PlacedZone = null;
            PlacedZoneId = null;
            gameObject.SetActive(true); // Bring back hidden container items!
            transform.localScale = baseScale;
            StopAllCoroutines();
            StartCoroutine(AnimateReject());
        }

        private IEnumerator AnimateShrinkIntoContainer(Vector3 targetPos)
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6.5f;
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, targetPos, s);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, s);
                yield return null;
            }
            transform.position = targetPos;
            transform.localScale = Vector3.zero;
            gameObject.SetActive(false);
        }

        private IEnumerator AnimateSnap(Vector3 targetPos, float targetScaleFactor = 0.96f)
        {
            Vector3 startPos = transform.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 8f;
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, targetPos, s);
                float bounce = 1f + Mathf.Sin(s * Mathf.PI) * 0.14f;
                transform.localScale = baseScale * (targetScaleFactor * bounce);
                yield return null;
            }
            transform.position = targetPos;
            transform.localScale = baseScale * targetScaleFactor;
        }

        private IEnumerator AnimateReject()
        {
            Vector3 startPos = transform.position;
            transform.localScale = baseScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6f;
                float s = Mathf.SmoothStep(0f, 1f, t);
                float shake = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.12f;
                transform.position = Vector3.Lerp(startPos, homePosition, s) + new Vector3(shake, 0f, 0f);
                yield return null;
            }
            transform.position = homePosition;
        }

        private Vector3 GetPointerWorldPosition()
        {
            Vector3 screenPos = Input.mousePosition;
            screenPos.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
            return mainCamera.ScreenToWorldPoint(screenPos);
        }

        private DropZone2D FindBestValidZone()
        {
            DropZone2D[] zones = FindObjectsByType<DropZone2D>(FindObjectsSortMode.None);
            DropZone2D best = null;
            float bestDist = float.MaxValue;

            foreach (DropZone2D zone in zones)
            {
                if (!validZoneIds.Contains(zone.zoneId)) continue;
                float dist = Vector2.Distance(transform.position, zone.transform.position);
                if (dist <= zone.snapRadius && dist < bestDist)
                {
                    bestDist = dist;
                    best = zone;
                }
            }

            return best;
        }

        private void UpdateZoneHighlight()
        {
            DropZone2D best = FindBestValidZone();
            if (best == activeHighlightedZone) return;

            ClearZoneHighlight();
            activeHighlightedZone = best;
            if (activeHighlightedZone != null)
            {
                activeHighlightedZone.SetHighlight(true);
            }
        }

        private void ClearZoneHighlight()
        {
            if (activeHighlightedZone != null)
            {
                activeHighlightedZone.SetHighlight(false);
                activeHighlightedZone = null;
            }
        }
    }
}
