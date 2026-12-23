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
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class DraggableItem2D : MonoBehaviour
    {
        public string itemId;
        public string displayName;
        public ItemCategory Category;
        public Rect ReservedInk => placement.ink;
        public SlotPlacement Placement => placement;
        public PlacedItem Snapshot => new PlacedItem {
            itemId=this.itemId,zoneId=PlacedZoneId,x=PlacedPosition.x,y=PlacedPosition.y,
            angle=placement.rotationZ,scaleX=placement.finalScale.x,scaleY=placement.finalScale.y,
            order=placement.sortingOrder,stored=placement.grid==null && PlacedZone && PlacedZone.behavior==ZoneBehavior.Container
        };
        public bool HasVisiblePreview => preview.Exists(p=>p && p.enabled);
        public Color ContactShadow { get; set; }
        public bool ShadowVisible => shadow && shadow.enabled;
        Color dragShadow;
        public string ArtKey {get; private set;}
        Bounds dragInk,dragBounds;
        float[] dragFoot;
        Vector2 trayInk;
        public Vector2 TrayInk => trayInk;
        bool moved;
        Vector3 pressWorld;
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
        private Color originalColor;
        private int baseSortingOrder;
        private DropZone2D activeHighlightedZone;
        private Vector3 releasePoint, visualTarget;
        private BoxCollider2D hitBox;
        private SpriteRenderer shadow;
        private PackingGrid.Shape shape=PackingGrid.Shape.Single;
        private SlotPlacement placement;
        private readonly List<SpriteRenderer> preview=new List<SpriteRenderer>();
        public Vector2 PreviewCenter { get; private set; }
        public bool PreviewValid { get; private set; }
        public Vector2 PlacedCenter => placement.worldPosition;
        public Vector2 PlacementSize => placement.size;
        public void SetFootprint(Vector2Int[] cells)
        {
            shape=cells!=null && cells.Length>0 ? new PackingGrid.Shape(cells) : PackingGrid.Shape.Single;
        }

        void OnDestroy()
        {
            foreach(var marker in preview) if(marker) Destroy(marker.gameObject);
        }

        void OnDisable()
        {
            if(!isDragging) return;
            isDragging=false;
            touchId=-1;
            CameraController2D.IsDraggingItem=false;
            ClearZoneHighlight();
            if(shadow && spriteRenderer && hitBox) SetTraySlot(TraySlot);
        }

        void OnApplicationFocus(bool focus) { if(!focus) CancelDrag(); }
        void OnApplicationPause(bool paused) { if(paused) CancelDrag(); }
        public Sprite OriginalArt => originalSprite ? originalSprite : spriteRenderer.sprite;

        private void Awake()
        {
            mainCamera = Camera.main;
            hitBox=GetComponent<BoxCollider2D>();
            shadow=TidyRoom.UI.RoomSprites.Shadow(transform,1,1,0,29);
            dragShadow=shadow.color;
            shadow.enabled=false;
            homePosition = transform.position;
            baseScale = transform.localScale;
            baseRotation = transform.rotation;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                baseSortingOrder = spriteRenderer.sortingOrder;
                originalColor = spriteRenderer.color;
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
            StopCoroutine(nameof(WiggleRoutine));
            var center=spriteRenderer.bounds.center;
            shape=shape.Clockwise();
            baseRotation *= Quaternion.Euler(0, 0, -90f);
            transform.rotation = baseRotation;
            transform.position+=center-spriteRenderer.bounds.center;
            NeedsTurn = !FreePlacement && !(Zones?.Exists(z=>z.Grid!=null && validZoneIds.Contains(z.zoneId)) ?? false)
                && Quaternion.Angle(baseRotation, Quaternion.identity) > 1;
            if(isDragging) UpdateZoneHighlight();
        }

        public bool NeedsTurn { get; private set; }
        public void StartSideways()
        {
            shape=shape.Clockwise().Clockwise().Clockwise();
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
            if (!isDragging) transform.position = TrayPivot;
        }

        Vector3 TrayPivot => homePosition-baseRotation*Vector3.Scale(baseScale,OriginalArt.bounds.center);

        public void SetTraySlot(int index)
        {
            ClearZoneHighlight();
            StopAllCoroutines();
            TraySlot = index;
            if(originalSprite) spriteRenderer.sprite = originalSprite;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = baseSortingOrder;
            homePosition = new Vector3(index - 2.5f, trayY, 0);
            transform.position = TrayPivot;
            transform.localScale = baseScale;
            transform.rotation = baseRotation;
            shadow.enabled=false;
            var box = hitBox;
            box.size = new Vector2(.92f / baseScale.x, .92f / baseScale.y);
            box.offset = OriginalArt.bounds.center;
            box.enabled = true;
        }

        private int touchId = -1;

        // Unity mouse messages remain the desktop fallback. Touch tracks a single finger.
        private void OnMouseDown() { if(Input.touchCount==0) BeginDrag(Input.mousePosition); }
        private void OnMouseDrag() { if(touchId<0 && Input.touchCount==0) MoveDrag(Input.mousePosition); }
        private void OnMouseUp() { if(touchId<0 && Input.touchCount==0) { MoveDrag(Input.mousePosition); EndDrag(); } }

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

        public bool CanGrabAt(Vector2 screenPoint)
        {
            return mainCamera && hitBox && hitBox.enabled && gameObject.activeInHierarchy &&
                   hitBox.OverlapPoint(GetPointerWorldPosition(screenPoint));
        }

        public bool BeginDrag(Vector2 screenPoint)
        {
            if (IsPlaced || InputLocked || CameraController2D.IsDraggingItem || !CanGrabAt(screenPoint)) return false;
            isDragging = true;
            CameraController2D.IsDraggingItem = true;
            Vector3 pointerWorld = GetPointerWorldPosition(screenPoint);
            pressWorld=pointerWorld;
            moved=false;
            var art=FoldedSprite ? FoldedSprite : OriginalArt;
            ArtKey=OriginalArt.name;
            trayInk=Vector2.Scale(PlacementGeometry.InkBounds(OriginalArt).size,baseScale);
            dragInk=PlacementGeometry.InkBounds(art);
            dragFoot=PlacementGeometry.Foot(art.name);
            dragBounds=art.bounds;
            dragOffset = spriteRenderer.bounds.center - pointerWorld;

            StopAllCoroutines();
            releasePoint=spriteRenderer.bounds.center;
            visualTarget=releasePoint;
            shadow.enabled=false;
            shadow.color=dragShadow;
            shadow.sortingOrder=RoomOrder.Drag-1;
            shadow.transform.localRotation=Quaternion.identity;
            shadow.transform.localScale=new Vector3(1.02f/baseScale.x,.44f/baseScale.y,1);
            shadow.transform.localPosition=new Vector3(.05f/baseScale.x,-.28f/baseScale.y,.03f);
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = RoomOrder.Drag;
            }
            HapticManager.LightImpact();

            OnSelected?.Invoke(this);
            return true;
        }

        public void MoveDrag(Vector2 screenPoint)
        {
            if (!isDragging || IsPlaced) return;
            // Judge the actual release point, even on short, fast swipes.
            var pointer=GetPointerWorldPosition(screenPoint);
            if(!moved && (pointer-pressWorld).sqrMagnitude<.0025f) return;
            moved=shadow.enabled=true;
            releasePoint=pointer+dragOffset;
            releasePoint.z=homePosition.z;
            visualTarget=releasePoint;
            UpdateZoneHighlight();
        }

        void LateUpdate()
        {
            if (!isDragging || !moved) return;
            float follow=1-Mathf.Exp(-34f*Time.unscaledDeltaTime);
            var center=spriteRenderer.bounds.center;
            var delta = visualTarget-center;
            float lean=Mathf.Clamp(-delta.x*5,-9,9)-3;

            transform.localScale=Vector3.Lerp(transform.localScale,baseScale*1.16f,follow);
            transform.rotation=Quaternion.Slerp(transform.rotation,baseRotation*Quaternion.Euler(0,0,lean),follow);
            transform.position+=Vector3.Lerp(center,visualTarget,follow)-spriteRenderer.bounds.center;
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
            if (!moved || Vector2.Distance(releasePoint,homePosition)<.23f)
            {
                SetTraySlot(TraySlot);
                return;
            }
            if (TryPlacement(out var matchedZone,out var slot) && matchedZone.Reserve(this,slot,shape))
            {
                IsPlaced = true;
                hitBox.enabled = false;
                PlacedZone = matchedZone;
                PlacedZoneId = matchedZone.zoneId;
                slot.worldPosition.z=homePosition.z;
                placement=slot;
                PlacedPosition=slot.worldPosition;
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
                }
                if (slot.grid==null && matchedZone.behavior == ZoneBehavior.Container)
                {
                    StartCoroutine(AnimateShrinkIntoContainer(PlacedPosition));
                }
                else
                {
                    var bounds=spriteRenderer.sprite.bounds;
                    var rotation=Quaternion.Euler(0,0,slot.rotationZ);
                    var finalScale=slot.grid==null ? slot.finalScale : ScaleFor(slot,rotation);
                    placement.finalScale=finalScale;
                    var center=spriteRenderer.bounds.center;
                    transform.rotation=rotation;
                    transform.position+=center-spriteRenderer.bounds.center;
                    if(FreePlacement && slot.grid!=null && shape.Size==Vector2Int.one)
                    {
                        // Keep the logical grid centre for reservations. Align the
                        // visible footprint to the bottom edge of this cell.
                        var local=PlacementGeometry.ProjectInk(dragInk,dragFoot,Vector3.zero,rotation,finalScale);
                        PlacedPosition-=new Vector3(local.center.x,local.yMin+slot.size.y*.5f,0);
                        placement.ink=new Rect(local.position+(Vector2)PlacedPosition,local.size);
                    }
                    else PlacedPosition-=rotation*Vector3.Scale(bounds.center,finalScale);
                    StartCoroutine(AnimateSnap(PlacedPosition,finalScale));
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
            shadow.enabled=false;
            if (PlacedZone != null)
            {
                PlacedZone.ReleaseSlot(this,placement);
            }
            IsPlaced = false;
            PlacedZone = null;
            PlacedZoneId = null;
            gameObject.SetActive(true);
            if(originalSprite) spriteRenderer.sprite=originalSprite;
            spriteRenderer.sortingOrder=baseSortingOrder;
            hitBox.enabled=true;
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
            Core.VFX.JuiceEffects.SpawnSparkles(placement.worldPosition,new Color(1f,.83f,.31f));
        }

        private IEnumerator AnimateSnap(Vector3 targetPos,Vector3 endScale)
        {
            Vector3 startPos=transform.position;
            Vector3 startScale=transform.localScale;
            for(float t=0;t<1;t+=Time.deltaTime*6.7f)
            {
                float eased=1-(1-t)*(1-t)*(1-t);
                transform.position=Vector3.Lerp(startPos,targetPos,eased)+Vector3.up*(.09f*Mathf.Sin(Mathf.PI*t));
                transform.localScale=Vector3.Lerp(startScale,endScale,eased);
                yield return null;
            }
            transform.position=targetPos;
            transform.localScale=endScale;
            Land();
            for (float t=0;t<1;t+=Time.deltaTime*5)
            {
                float squish=.19f*Mathf.Sin(t*Mathf.PI*2.35f)*(1-t);
                var bounce=placement.grid==null && placement.support==null ? new Vector3(1+squish,1-squish,1) :
                    new Vector3(1-Mathf.Abs(squish)*.35f,1-Mathf.Abs(squish)*.35f,1);
                transform.localScale=Vector3.Scale(endScale,bounce);
                var anchor=placement.worldPosition-transform.rotation*Vector3.Scale(spriteRenderer.sprite.bounds.center,transform.localScale);
                if(placement.support!=null || (FreePlacement && placement.grid!=null && placement.ink.width>0))
                {
                    var rect=PlacementGeometry.ProjectInk(dragInk,dragFoot,anchor,transform.rotation,transform.localScale);
                    anchor.x+=placement.ink.center.x-rect.center.x;
                    anchor.y+=placement.mounted ? placement.ink.center.y-rect.center.y : placement.ink.yMin-rect.yMin;
                }
                transform.position=anchor;
                yield return null;
            }
            transform.localScale=endScale;
            transform.position=targetPos;
            RestShadow();
        }

        // Reuse the drag halo. Keep the ellipse parallel to the furniture,
        // even when the artwork has its own lean or a non-central pivot.
        void RestShadow()
        {
            var line=placement.support;
            if((line==null && placement.ink.width<=0) || placement.mounted || ContactShadow.a<=0) return;
            var ink=placement.ink;
            float slope=line==null?0:Mathf.Atan2(line.endY-line.y,line.endX-line.x)*Mathf.Rad2Deg;
            var t=shadow.transform;
            t.rotation=Quaternion.Euler(0,0,slope);
            t.position=new Vector3(ink.center.x,ink.yMin,transform.position.z+.02f);
            var size=shadow.sprite.bounds.size;
            t.localScale=new Vector3(ink.width*1.65f/(size.x*transform.lossyScale.x),
                Mathf.Min(ink.width,ink.height)*.36f/(size.y*transform.lossyScale.y),1);
            shadow.sortingOrder=placement.sortingOrder-1;
            shadow.color=ContactShadow;
            shadow.enabled=true;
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
                transform.position = Vector3.Lerp(startPos, TrayPivot, s) + new Vector3(shake, 0f, 0f);
                yield return null;
            }
            transform.position = TrayPivot;
        }

        private Vector3 GetPointerWorldPosition(Vector3 screenPos)
        {
            return PlacementGeometry.Pointer(mainCamera,screenPos,homePosition.z);
        }

        Vector3 ScaleFor(SlotPlacement slot,Quaternion rotation)
        {
            if(slot.grid!=null && shape.Size!=Vector2Int.one)
            {
                var extent=Mathf.Abs((rotation*Vector3.right).x)>.5f ? slot.size : new Vector2(slot.size.y,slot.size.x);
                return new Vector3(extent.x/dragBounds.size.x,extent.y/dragBounds.size.y,baseScale.z);
            }
            var visible=PlacementGeometry.ProjectInk(dragInk,dragFoot,Vector3.zero,rotation,Vector3.one);
            float uniform=.93f*Mathf.Min(slot.size.x/visible.width,slot.size.y/visible.height);
            return new Vector3(uniform,uniform,1);
        }

        // The authored drop rectangle is a gesture target. The painted support
        // line is the contact constraint, independent of the sprite pivot.
        public bool AlignToSupport(ref SlotPlacement slot,Rect room)
        {
            var rotation=Quaternion.Euler(0,0,slot.rotationZ);
            var line=slot.support;
            if(line==null)
            {
                slot.finalScale=ScaleFor(slot,rotation);
                var pivot=slot.worldPosition-rotation*Vector3.Scale(dragBounds.center,slot.finalScale);
                slot.ink=PlacementGeometry.Project(dragInk,pivot,rotation,slot.finalScale);
                return true;
            }

            // Fit the visible, rotated ink once. Tray scale, transparent padding
            // and the size of the gesture target do not determine display size.
            var natural=PlacementGeometry.ProjectInk(dragInk,dragFoot,Vector3.zero,rotation,Vector3.one);
            var profile=PlacementGeometry.SizeFor(ArtKey);
            float capacity=Mathf.Min(slot.size.x/natural.width,slot.size.y/natural.height);
            float trayExtent=Mathf.Max(trayInk.x,trayInk.y);
            float factor=Mathf.Clamp(trayExtent/Mathf.Max(natural.width,natural.height),.92f*capacity,.95f*capacity);
            if(profile!=null && factor*Mathf.Max(natural.width,natural.height)<profile.minimum-.001f) return false;
            slot.finalScale=new Vector3(factor,factor,1);
            var local=PlacementGeometry.ProjectInk(dragInk,dragFoot,-(rotation*Vector3.Scale(dragBounds.center,slot.finalScale)),rotation,slot.finalScale);
            var contact=new Vector2(local.center.x,slot.mounted?local.center.y:local.yMin);
            var center=(Vector2)slot.worldPosition-contact;
            slot.ink=new Rect(local.position+center,local.size);
            if(!PlacementGeometry.Contains(room,slot.ink)) return false;
            foreach(var zone in Zones) if(zone.Blocks(slot)) return false;
            slot.worldPosition=center;
            return true;
        }

        bool TryPlacement(out DropZone2D best,out SlotPlacement slot)
        {
            best=null;
            slot=default;
            if(Zones==null) return false;
            float closest=float.PositiveInfinity;
            foreach(var zone in Zones)
            {
                if(!zone.Accepts(this)) continue;
                if(zone.Grid!=null ? !zone.Grid.Bounds.Contains(releasePoint) : !zone.IsWithinSnapRadius(releasePoint)) continue;
                float distance=((Vector2)(releasePoint-zone.transform.position)).sqrMagnitude;
                if(distance>=closest) continue;
                closest=distance;
                best=zone;
            }
            return best && best.Preview(releasePoint,shape,baseRotation.eulerAngles.z,out slot,this)
                && !NeedsTurn && (CanPlace==null || CanPlace());
        }

        private void UpdateZoneHighlight()
        {
            bool valid=TryPlacement(out var zone,out var slot);
            var best=valid && slot.grid==null ? zone : null;
            if(best!=activeHighlightedZone)
            {
                if(activeHighlightedZone) activeHighlightedZone.SetHighlight(false);
                activeHighlightedZone=best;
                if(best) best.SetHighlight(true);
            }
            if(best && slot.support!=null) best.FocusGlow(slot.ink.center);
            if(valid && !PreviewValid) HapticManager.LightImpact();
            PreviewValid=valid;
            PreviewCenter=slot.size==Vector2.zero ? (Vector2)releasePoint : (Vector2)slot.worldPosition;
            int count=slot.grid!=null ? shape.Cells.Length : 1;
            while(preview.Count<count)
            {
                var marker=new GameObject("Drop preview").AddComponent<SpriteRenderer>();
                marker.sprite=TidyRoom.Gameplay.PlaceholderSpriteFactory.GetSquareSprite();
                marker.sortingOrder=RoomOrder.Preview;
                marker.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
                preview.Add(marker);
            }
            for(int i=0;i<preview.Count;i++)
            {
                var marker=preview[i];
                marker.enabled=i<count;
                if(!marker.enabled) continue;
                var size=slot.grid?.CellSize ?? (slot.support!=null ? slot.ink.size : slot.size);
                if(size==Vector2.zero) size=Vector2.Scale(OriginalArt.bounds.size,baseScale);
                var pos=slot.grid!=null ? slot.grid.Center(slot.origin+shape.Cells[i],Vector2Int.one) : PreviewCenter;
                marker.transform.position=slot.support!=null ? slot.ink.center : pos;
                var unit=marker.sprite.bounds.size;
                marker.transform.localScale=new Vector3(size.x/unit.x,size.y/unit.y,1);
                marker.color=valid ? new Color(.25f,1,.5f,.67f) : new Color(1,.18f,.12f,.78f);
            }
            spriteRenderer.color=originalColor*(valid ? new Color(1,1,1,.72f) : new Color(1,.6f,.55f,.76f));
        }

        private void ClearZoneHighlight()
        {
            foreach(var marker in preview) if(marker) marker.enabled=false;
            PreviewValid=false;
            if(spriteRenderer) spriteRenderer.color=originalColor;
            if (activeHighlightedZone != null)
            {
                activeHighlightedZone.SetHighlight(false);
                activeHighlightedZone = null;
            }
        }
    }
}
