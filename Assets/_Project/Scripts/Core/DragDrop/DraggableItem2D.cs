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
        private Vector3 releasePoint, visualTarget;
        private BoxCollider2D hitBox;
        private SpriteRenderer shadow;
        public Sprite OriginalArt => originalSprite ? originalSprite : spriteRenderer.sprite;

        private void Awake()
        {
            mainCamera = Camera.main;
            hitBox=GetComponent<BoxCollider2D>();
            shadow=TidyRoom.UI.RoomSprites.Shadow(transform,1,1,0,29);
            shadow.enabled=false;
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
        public string SuggestedZoneId;
        public Func<bool> CanPlace;
        public bool FreePlacement;
        public Sprite FoldedSprite;
        private Sprite originalSprite;
        public bool FoldOnPlacement { get; set; }
        public int TraySlot { get; private set; }

        public List<DropZone2D> Zones { private get; set; }
        private float trayY = -3.58f;
        public void SetTrayHeight(float y)
        {
            trayY = y;
            if (IsPlaced || !gameObject.activeSelf) return;
            homePosition.y = y;
            if (!isDragging) transform.position = homePosition;
        }

        public void SetTraySlot(int index)
        {
            StopAllCoroutines();
            TraySlot = index;
            if(originalSprite) spriteRenderer.sprite = originalSprite;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = baseSortingOrder;
            homePosition = new Vector3(index - 2.5f, trayY, 0);
            transform.position = homePosition;
            transform.localScale = baseScale;
            transform.rotation = baseRotation;
            shadow.enabled=false;
            var box = hitBox;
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

        public void CancelDrag()
        {
            if (!isDragging) return;
            isDragging=false;
            touchId=-1;
            CameraController2D.IsDraggingItem=false;
            ClearZoneHighlight();
            SetTraySlot(TraySlot);
        }

        public bool BeginDrag(Vector2 screenPoint)
        {
            if (IsPlaced || InputLocked || CameraController2D.IsDraggingItem) return false;
            if (!mainCamera || !hitBox || !hitBox.enabled || !gameObject.activeInHierarchy) return false;
            if (!hitBox.OverlapPoint(GetPointerWorldPosition(screenPoint))) return false;
            isDragging = true;
            CameraController2D.IsDraggingItem = true;
            Vector3 pointerWorld = GetPointerWorldPosition(screenPoint);
            dragOffset = transform.position - pointerWorld;

            StopAllCoroutines();
            releasePoint=transform.position;
            visualTarget=releasePoint+Vector3.up*.24f;
            shadow.enabled=true;
            shadow.transform.localScale=new Vector3(1.02f/baseScale.x,.44f/baseScale.y,1);
            shadow.transform.localPosition=new Vector3(.05f/baseScale.x,-.28f/baseScale.y,.03f);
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
            // Judge the actual release point, even on short, fast swipes.
            releasePoint=GetPointerWorldPosition(screenPoint)+dragOffset;
            releasePoint.z=homePosition.z;
            visualTarget=releasePoint+Vector3.up*.24f;
            UpdateZoneHighlight();
        }

        void LateUpdate()
        {
            if (!isDragging) return;
            float follow=1-Mathf.Exp(-34f*Time.unscaledDeltaTime);
            var delta = visualTarget-transform.position;
            float lean=Mathf.Clamp(-delta.x*5,-9,9)-3;
            transform.position=Vector3.Lerp(transform.position,visualTarget,follow);
            transform.localScale=Vector3.Lerp(transform.localScale,baseScale*1.16f,follow);
            transform.rotation=Quaternion.Slerp(transform.rotation,baseRotation*Quaternion.Euler(0,0,lean),follow);
        }

        public void EndDrag()
        {
            touchId=-1;
            if(isDragging && InputLocked) { CancelDrag(); return; }
            if (!isDragging || IsPlaced) return;
            isDragging = false;
            touchId = -1;
            CameraController2D.IsDraggingItem = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = baseSortingOrder;
            }

            ClearZoneHighlight();
            shadow.enabled=false;
            if (Vector2.Distance(releasePoint,homePosition)<.23f)
            {
                SetTraySlot(TraySlot);
                return;
            }
            DropZone2D matchedZone = FindBestValidZone();
            if (matchedZone != null && !NeedsTurn && (CanPlace == null || CanPlace()))
            {
                IsPlaced = true;
                hitBox.enabled = false;
                PlacedZone = matchedZone;
                PlacedZoneId = matchedZone.zoneId;
                SlotPlacement slot = FreePlacement ?
                    new SlotPlacement { worldPosition=releasePoint,scaleMultiplier=.91f,sortingOrder=10 } :
                    matchedZone.GetSlotPlacement(homePosition.z);
                PlacedPosition = slot.worldPosition;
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
                if (!FreePlacement && matchedZone.behavior == ZoneBehavior.Container)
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
            if (PlacedZone != null && !FreePlacement)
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
            Land();
            gameObject.SetActive(false);
        }

        void Land()
        {
            Core.VFX.JuiceEffects.SpawnSparkles(PlacedPosition,new Color(1f,.83f,.31f));
        }

        private IEnumerator AnimateSnap(Vector3 targetPos, float targetScaleFactor)
        {
            Vector3 startPos=transform.position;
            Vector3 startScale=transform.localScale;
            Vector3 endScale=baseScale*targetScaleFactor;
            for(float t=0;t<1;t+=Time.deltaTime*6.7f)
            {
                float eased=1-(1-t)*(1-t)*(1-t);
                transform.position=Vector3.Lerp(startPos,targetPos,eased)+Vector3.up*(.09f*Mathf.Sin(Mathf.PI*t));
                transform.localScale=Vector3.Lerp(startScale,endScale,eased);
                yield return null;
            }
            transform.position=targetPos;
            Land();
            for (float t=0;t<1;t+=Time.deltaTime*5)
            {
                float squish=.19f*Mathf.Sin(t*Mathf.PI*2.35f)*(1-t);
                transform.localScale=Vector3.Scale(endScale,new Vector3(1+squish,1-squish,1));
                yield return null;
            }
            transform.localScale=endScale;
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
            if (Zones == null) return null;
            DropZone2D best = null;
            float bestDist = float.MaxValue;

            if (FreePlacement && (Mathf.Abs(releasePoint.x)>2.71f || Mathf.Abs(releasePoint.y)>2.54f)) return null;
            foreach (DropZone2D zone in Zones)
            {
                if (!validZoneIds.Contains(zone.zoneId)) continue;
                if (FreePlacement) return zone;
                float dist = (releasePoint-zone.transform.position).sqrMagnitude;
                if (dist < bestDist && zone.IsWithinSnapRadius(releasePoint))
                {
                    bestDist = dist;
                    best = zone;
                }
            }
            return best;
        }

        private void UpdateZoneHighlight()
        {
            DropZone2D best = FreePlacement || NeedsTurn ? null : FindBestValidZone();
            if (best == activeHighlightedZone) return;

            ClearZoneHighlight();
            activeHighlightedZone = best;
            if (activeHighlightedZone != null)
            {
                activeHighlightedZone.SetHighlight(true);
                HapticManager.LightImpact();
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
