using System.Collections.Generic;
using TidyRoom.Data;
using UnityEngine;

namespace Core.DragDrop
{
    public struct SlotPlacement
    {
        public Vector3 worldPosition;
        public float rotationZ;
        public int sortingOrder;
        public Vector2 size;
        public int index;
        public Vector2Int origin;
        public PackingGrid grid;
        public SupportLine support;
        public SupportSurface owner;
        public Rect ink;
        public Vector3 finalScale;
        public bool mounted;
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

        readonly List<SlotPlacement> slots = new List<SlotPlacement>();
        readonly Dictionary<int,DraggableItem2D> occupied = new Dictionary<int,DraggableItem2D>();
#if UNITY_EDITOR
        public IEnumerable<SlotPlacement> VacantSeats()
        {
            foreach(var seat in slots)
                if(seat.support!=null && !occupied.ContainsKey(seat.index)) yield return seat;
        }
#endif
        public PackingGrid Grid { get; set; }
        public SupportSurface Surface { get; private set; }
        public Rect RoomBounds { get; private set; }
        public bool Accepts(DraggableItem2D item) => item.validZoneIds.Contains(zoneId) &&
            (Surface==null || Surface.Allows(item.Category));
        public bool Blocks(SlotPlacement candidate)
        {
            foreach(var piece in occupied.Values)
                if(piece && PlacementGeometry.Conflict(candidate,piece.Placement)) return true;
            return false;
        }

        public void BindSupport(SupportSurface surface,Rect room)
        {
            Surface=surface;
            RoomBounds=room;
            if(surface==null || surface.lines==null || surface.lines.Length==0) return;
            slots.Clear();
            foreach(var line in surface.lines)
            {
                for(int i=0;i<line.count;i++)
                {
                    var authored=customSlots[slots.Count];
                    Vector2 contact=authored.bottomCenter;
                    if(line.mounted) contact.y+=authored.maxSize.y*.5f;
                    slots.Add(new SlotPlacement {
                        index=slots.Count, owner=surface, support=line, mounted=line.mounted,
                        worldPosition=contact,
                        size=authored.maxSize,
                        rotationZ=authored.rotationZ,
                        sortingOrder=authored.sortingOrder
                    });
                }
            }
        }
        public Rect Bounds => new Rect((Vector2)transform.position-zoneSize*.5f,zoneSize);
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
            if(TryGetComponent<BoxCollider2D>(out var box))
            {
                box.size=bounds;
                box.offset=Vector2.zero;
            }
            zoneRenderer.color = idleColor;
            zoneRenderer.enabled = idleAlpha > 0;
            glow = new GameObject("Target glow").AddComponent<SpriteRenderer>();
            glow.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
            glow.sprite = TidyRoom.UI.RoomSprites.Halo;
            glow.transform.SetParent(transform,false);
            glow.transform.localScale = new Vector3((size.x+1.12f)/baseScale.x, (size.y+1.02f)/baseScale.y,1);
            glow.sortingOrder=RoomOrder.Target;
            glow.color=new Color(.53f,1f,.65f,.82f);
            SetHighlight(false);
        }

        public bool IsHighlighted => glow && glow.enabled;
        public void SetHighlight(bool highlighted)
        {
            targeted = highlighted;
            if (glow) glow.enabled = targeted || hint;
        }

        public Vector3 Aim(DraggableItem2D item,out string target)
        {
            target=label;
            foreach(var slot in slots)
            {
                if(slot.support==null || occupied.ContainsKey(slot.index) || !slot.support.Allows(item.OriginalArt.name)) continue;
                if(!string.IsNullOrEmpty(slot.support.label)) target=slot.support.label;
                return slot.worldPosition;
            }
            return transform.position;
        }

        public void FocusGlow(Vector3 point)
        {
            if(glow && Surface?.lines?.Length>0)
            {
                glow.transform.position=point;
                glow.transform.localScale=new Vector3(1.6f/baseScale.x,1.6f/baseScale.y,1);
            }
        }

        public void HintGlow() => HintGlow(transform.position);

        public void HintGlow(Vector3 point)
        {
            FocusGlow(point);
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

        public void ClearContents()
        {
            StoredCount=0;
            Finish();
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

        // Plan once, before any drag. Adjacent furniture can have intersecting
        // target rectangles, so all visible slots use the same room plan.
        public void PlanSlots(List<Rect> roomSlots,float itemWidth,int capacity,float playWidth)
        {
            if(behavior==ZoneBehavior.Container || Grid!=null) return;
            var bounds=Bounds;
            bounds.xMin=Mathf.Max(bounds.xMin,-playWidth*.5f);
            bounds.xMax=Mathf.Min(bounds.xMax,playWidth*.5f);
            if(customSlots.Count==0)
            {
                int columns=Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(capacity*bounds.width/bounds.height)),1,Mathf.Max(1,capacity));
                int rows=Mathf.Max(1,Mathf.CeilToInt((float)capacity/columns));
                var layout=new PackingGrid(bounds,new Vector2Int(columns,rows));
                for(int i=0;i<columns*rows;i++)
                {
                    var center=layout.Center(new Vector2Int(i%columns,i/columns),Vector2Int.one);
                    AddSlot(roomSlots,bounds,center,Mathf.Min(layout.CellSize.x,layout.CellSize.y),1,0,5+i);
                }
                return;
            }
            foreach(var authored in customSlots)
                slots.Add(new SlotPlacement{index=slots.Count,worldPosition=authored.bottomCenter,
                    size=authored.maxSize,rotationZ=authored.rotationZ,sortingOrder=authored.sortingOrder,
                    support=new SupportLine{x=authored.bottomCenter.x-authored.maxSize.x*.5f,
                        endX=authored.bottomCenter.x+authored.maxSize.x*.5f,y=authored.bottomCenter.y,
                        endY=authored.bottomCenter.y,count=1,clearance=authored.maxSize.y}});
        }

        bool AddSlot(List<Rect> used,Rect bounds,Vector2 desired,float width,float scale,float angle,int order)
        {
            // The closest legal square touches either the desired centre,
            // the zone edge, or a previously planned slot edge.
            float side=Mathf.Min(width,Mathf.Min(bounds.width,bounds.height));
            for(int attempt=0;attempt<24 && side>0;attempt++,side*=.9f)
            {
                float half=side*.5f;
                var xs=new List<float>{Mathf.Clamp(desired.x,bounds.xMin+half,bounds.xMax-half)};
                var ys=new List<float>{Mathf.Clamp(desired.y,bounds.yMin+half,bounds.yMax-half)};
                foreach(var r in used)
                {
                    if(!r.Overlaps(bounds)) continue;
                    xs.Add(r.xMin-half);
                    xs.Add(r.xMax+half);
                    ys.Add(r.yMin-half);
                    ys.Add(r.yMax+half);
                }
                float best=float.PositiveInfinity;
                Rect chosen=default;
                foreach(float x in xs)
                foreach(float y in ys)
                {
                    var rect=new Rect(x-half,y-half,side,side);
                    const float epsilon=.00001f;
                    if(rect.xMin<bounds.xMin-epsilon || rect.yMin<bounds.yMin-epsilon ||
                        rect.xMax>bounds.xMax+epsilon || rect.yMax>bounds.yMax+epsilon) continue;
                    var inner=new Rect(rect.min+Vector2.one*epsilon,rect.size-Vector2.one*(2*epsilon));
                    bool blocked=false;
                    foreach(var r in used) if(r.Overlaps(inner)) { blocked=true; break; }
                    float distance=(rect.center-desired).sqrMagnitude;
                    if(blocked || distance>=best) continue;
                    best=distance;
                    chosen=rect;
                }
                if(float.IsInfinity(best)) continue;
                slots.Add(new SlotPlacement{worldPosition=chosen.center,size=chosen.size,
                    rotationZ=angle,sortingOrder=order,index=slots.Count});
                used.Add(chosen);
                return true;
            }
            return false;
        }

        public bool Preview(Vector2 point,PackingGrid.Shape shape,float angle,out SlotPlacement slot,DraggableItem2D item=null)
        {
            slot=default;
            if(Grid!=null)
            {
                var origin=Grid.Origin(point,shape);
                slot=new SlotPlacement{grid=Grid,origin=origin,worldPosition=Grid.Center(origin,shape.Size),
                    size=Vector2.Scale(Grid.CellSize,shape.Size),rotationZ=angle,sortingOrder=10};
                return Grid.Bounds.Contains(point) && Grid.Fits(origin,shape);
            }
            if(behavior==ZoneBehavior.Container)
            {
                slot=new SlotPlacement{worldPosition=transform.position,size=zoneSize,sortingOrder=1};
                return true;
            }
            float closest=float.PositiveInfinity;
            foreach(var candidate in slots)
            {
                if(occupied.ContainsKey(candidate.index) ||
                    (item && candidate.support!=null && !candidate.support.Allows(item.ArtKey))) continue;
                var fitted=candidate;
                if(item && !item.AlignToSupport(ref fitted,RoomBounds)) continue;
                float d=(point-(Vector2)fitted.worldPosition).sqrMagnitude;
                if(d>=closest) continue;
                slot=fitted;
                closest=d;
            }
            return !float.IsInfinity(closest);
        }

        public bool Reserve(DraggableItem2D item,SlotPlacement slot,PackingGrid.Shape shape)
        {
            if(!Accepts(item)) return false;
            if(Grid!=null) return Grid.Reserve(item,slot.origin,shape);
            if(behavior==ZoneBehavior.Container)
            {
                StoredCount++;
                PulseOpenClose();
                return true;
            }
            return occupied.TryAdd(slot.index,item);
        }

        public void ReleaseSlot(DraggableItem2D item,SlotPlacement slot)
        {
            if(Grid!=null) Grid.Release(item);
            else if(behavior==ZoneBehavior.Container) StoredCount=Mathf.Max(0,StoredCount-1);
            else if(occupied.TryGetValue(slot.index,out var owner) && owner==item) occupied.Remove(slot.index);
        }

        public bool IsWithinSnapRadius(Vector2 worldPos)
        {
            foreach(var slot in slots)
                if(slot.support!=null && (worldPos-(Vector2)slot.worldPosition).sqrMagnitude<=slot.size.sqrMagnitude*.5f)
                    return true;
            Vector2 d=worldPos-(Vector2)transform.position;
            float x = Mathf.Max(.57f,Mathf.Min(snapRadius,zoneSize.x*.5f+.2f));
            float y = Mathf.Max(.55f,Mathf.Min(snapRadius,zoneSize.y*.5f+.18f));
            return Mathf.Abs(d.x)<=x && Mathf.Abs(d.y)<=y;
        }
    }
}
