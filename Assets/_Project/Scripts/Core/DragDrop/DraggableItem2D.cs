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
            baseRotation *= Quaternion.Euler(0, 0, -90f);
            transform.rotation = baseRotation;
            NeedsTurn = Quaternion.Angle(baseRotation, Quaternion.identity) > 1;
        }

        public bool NeedsTurn { get; private set; }
        public void StartSideways()
        {
            NeedsTurn = true;
            baseRotation = transform.rotation = Quaternion.Euler(0, 0, 90);
        }

        public string CategoryHint;
        public Func<bool> CanPlace;
        public bool FreePlacement;
        public Sprite FoldedSprite;
        private Sprite originalSprite;
        public bool FoldOnPlacement { get; set; }
        public int TraySlot { get; private set; }

        public void SetTraySlot(int index)
        {
            StopAllCoroutines();
            TraySlot = index;
            if(originalSprite) spriteRenderer.sprite = originalSprite;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = baseSortingOrder;
            homePosition = new Vector3(index - 2.5f, -3.58f, 0);
            transform.position = homePosition;
            transform.localScale = baseScale;
            transform.rotation = baseRotation;
            var box = GetComponent<BoxCollider2D>();
            box.size = new Vector2(.92f / baseScale.x, .92f / baseScale.y);
            box.offset = Vector2.zero;
            box.enabled = true;
        }

        private int touchId = -1;

        // Unity mouse messages remain the desktop fallback. Touch tracks a single finger.
        private void OnMouseDown() { if(Input.touchCount==0) BeginDrag(Input.mousePosition); }
        private void OnMouseDrag() { if(touchId<0 && Input.touchCount==0) MoveDrag(Input.mousePosition); }
        private void OnMouseUp() { if(touchId<0 && Input.touchCount==0) EndDrag(); }

        void Update()
        {
            if (IsPlaced || !isActiveAndEnabled) return;
            if (InputLocked)
            {
                if (isDragging) CancelDrag();
                return;
            }
            for (int i=0;i<Input.touchCount;i++)
            {
                Touch touch=Input.GetTouch(i);
                if (touch.phase==TouchPhase.Began && !CameraController2D.IsDraggingItem)
                {
                    if (!BeginDrag(touch.position)) continue;
                    touchId=touch.fingerId;
                }
                if(touch.fingerId!=touchId) continue;
                if(touch.phase==TouchPhase.Canceled) CancelDrag();
                else
                {
                    MoveDrag(touch.position);
                    if(touch.phase==TouchPhase.Ended) EndDrag();
                }
                return;
            }
            if(touchId>=0) CancelDrag();
        }

        void CancelDrag()
        {
            isDragging=false;
            touchId=-1;
            CameraController2D.IsDraggingItem=false;
            ClearZoneHighlight();
            SetTraySlot(TraySlot);
        }

        public bool BeginDrag(Vector2 screenPoint)
        {
            if (IsPlaced || InputLocked || CameraController2D.IsDraggingItem) return false;
            if (mainCamera == null) mainCamera = Camera.main;

            if (!GetComponent<Collider2D>().OverlapPoint(GetPointerWorldPosition(screenPoint))) return false;
            isDragging = true;
            CameraController2D.IsDraggingItem = true;
            Vector3 pointerWorld = GetPointerWorldPosition(screenPoint);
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
            return true;
        }

        public void MoveDrag(Vector2 screenPoint)
        {
            if (!isDragging || IsPlaced) return;
            Vector3 pointerWorld = GetPointerWorldPosition(screenPoint);
            Vector3 target = pointerWorld + dragOffset + Vector3.up * .24f;
            target.z = transform.position.z;
            transform.position = target;

            UpdateZoneHighlight();
        }

        public void EndDrag()
        {
            touchId=-1;
            if(isDragging && InputLocked) { CancelDrag(); return; }
            if (!isDragging || IsPlaced) return;
            isDragging = false;
            CameraController2D.IsDraggingItem = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = baseSortingOrder;
            }

            ClearZoneHighlight();

            if (Vector2.Distance(transform.position,homePosition)<.38f)
            {
                SetTraySlot(TraySlot);
                return;
            }
            DropZone2D matchedZone = FindBestValidZone();
            if (matchedZone != null && !NeedsTurn && (CanPlace == null || CanPlace()))
            {
                IsPlaced = true;
                GetComponent<Collider2D>().enabled = false;
                PlacedZone = matchedZone;
                PlacedZoneId = matchedZone.zoneId;
                SlotPlacement slot = matchedZone.GetSlotPlacement(transform.position.z);
                PlacedPosition = FreePlacement ? transform.position : slot.worldPosition;
                HapticManager.LightImpact();

                if (spriteRenderer != null)
                {
                    spriteRenderer.sortingOrder = slot.sortingOrder;
                }

                if (FoldedSprite && spriteRenderer)
                {
                    originalSprite = spriteRenderer.sprite;
                    spriteRenderer.sprite = FoldedSprite;
                    float scale = Mathf.Max(originalSprite.bounds.size.x,originalSprite.bounds.size.y) /
                        Mathf.Max(FoldedSprite.bounds.size.x,FoldedSprite.bounds.size.y);
                    transform.localScale *= scale;
                    slot.scaleMultiplier *= scale;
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
            if (FoldOnPlacement)
            {
                for (float f = 0; f < 1; f += Time.deltaTime * 5)
                {
                    transform.localScale = Vector3.Scale(startScale, new Vector3(
                        Mathf.Lerp(1,.63f, f * 2), Mathf.Lerp(1,.45f, f * 2 - 1), 1));
                    yield return null;
                }
                startScale = transform.localScale;
            }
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
                float bounce = Mathf.Sin(s * Mathf.PI) * .18f;
                transform.localScale = Vector3.Scale(baseScale, new Vector3(1 + bounce, 1 - bounce, 1)) * targetScaleFactor;
                yield return null;
            }
            transform.position = targetPos;
            transform.localScale = baseScale * targetScaleFactor;
        }

        private IEnumerator AnimateReject()
        {
            Vector3 startPos = transform.position;
            transform.rotation = baseRotation;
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

        private Vector3 GetPointerWorldPosition(Vector3 screenPos)
        {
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
                if (FreePlacement && zone.behavior != ZoneBehavior.Container &&
                    Mathf.Abs(transform.position.x)<2.7f && Mathf.Abs(transform.position.y)<2.55f) return zone;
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
