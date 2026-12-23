#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using TidyRoom.Data;
using TidyRoom.Gameplay;

namespace Core.DragDrop
{
    public static class PlacementAudit
    {
        public static int Validate(LevelManager manager,bool settled)
        {
            int issues=0;
            var scene=manager.gameObject.scene;
            string room=manager.currentLevel ? manager.currentLevel.levelId : scene.name;
            var identities=new Dictionary<string,Component>();
            var visible=new List<DraggableItem2D>();
            void Warn(Component obj,string expected,string why)
            {
                var sr=obj.GetComponentInChildren<Renderer>(true);
                issues++;
                Debug.LogWarning($"[Placement] {scene.name}/{room} {obj.name} id={obj.GetEntityId()} position={obj.transform.position:F4} bounds={(sr ? sr.bounds.ToString() : "none")} support={expected} result={why}",obj);
            }
            void Track(string key,Component item)
            {
                if(identities.TryGetValue(key,out var other))
                    Warn(item,key,$"duplicate of {other.name} id={other.GetEntityId()} at {other.transform.position:F4}");
                else identities.Add(key,item);
            }
            foreach(var z in Object.FindObjectsByType<DropZone2D>(FindObjectsInactive.Include))
            {
                if(z.gameObject.scene!=scene) continue;
                Track("zone/"+z.zoneId,z);
                if(z.Grid==null && z.behavior!=ZoneBehavior.Container && (z.Surface?.lines?.Length??0)==0)
                    Warn(z,z.zoneId,"missing support geometry");
            }
            foreach(var p in Object.FindObjectsByType<DraggableItem2D>(FindObjectsInactive.Include))
            {
                if(p.gameObject.scene!=scene) continue;
                Track("item/"+p.itemId,p);
                if(p.HasVisiblePreview && (p.IsPlaced || !Core.CameraTools.CameraController2D.IsDraggingItem))
                    Warn(p,p.PlacedZoneId,"stale preview");
                if(!p.IsPlaced) { if(settled) Warn(p,p.SuggestedZoneId,"unplaced at completion"); continue; }
                var zone=p.PlacedZone;
                if(!zone || !zone.Accepts(p)) { Warn(p,p.PlacedZoneId,"invalid category or missing zone"); continue; }
                if(!settled) continue;
                if(zone.behavior==ZoneBehavior.Container && zone.Grid==null)
                {
                    if(p.gameObject.activeInHierarchy) Warn(p,zone.zoneId,"stored item still visible");
                    continue;
                }
                var sr=p.GetComponent<SpriteRenderer>();
                if(!sr || !sr.enabled || !p.gameObject.activeInHierarchy) { Warn(p,zone.zoneId,"missing renderer or hidden piece"); continue; }
                var r=PlacementGeometry.Visible(sr);
                var slot=p.Placement;
                if(sr.sortingLayerID!=0 || sr.sortingOrder!=slot.sortingOrder || sr.sortingOrder>=RoomOrder.Stains ||
                    sr.sortingOrder<=RoomOrder.Bin) Warn(p,zone.zoneId,"unexpected layer or draw order");
                if(Mathf.Abs(p.transform.position.z-slot.worldPosition.z)>.001f) Warn(p,zone.zoneId,"unexpected Z");
                if(!PlacementGeometry.Contains(zone.Grid?.Bounds ?? zone.RoomBounds,r)) Warn(p,zone.zoneId,"outside play area");
                if(slot.support!=null)
                {
                    var size=PlacementGeometry.SizeFor(p.ArtKey);
                    float extent=Mathf.Max(r.width,r.height);
                    if(!slot.support.Allows(p.ArtKey) || r.xMin<slot.support.x-.001f || r.xMax>slot.support.endX+.001f)
                        Warn(p,zone.zoneId,"wrong support row or overhang");
                    if((size!=null && (extent<size.minimum-.001f || Mathf.Max(r.width/slot.size.x,r.height/slot.size.y)>.951f)) ||
                        Mathf.Abs(r.width-slot.ink.width)>.001f || Mathf.Abs(r.height-slot.ink.height)>.001f)
                        Warn(p,zone.zoneId,$"incorrect display size {extent:F3}");
                    float gap=(slot.mounted?r.center.y:r.yMin)-slot.support.Height(r.center.x);
                    if(Mathf.Abs(gap)>.001f) Warn(p,zone.zoneId,$"{(gap>0?"floating":"embedded")} gap={gap:F4}");
                }
                if(p.FreePlacement && slot.grid!=null && slot.ink.width>0)
                {
                    if(Mathf.Abs(r.yMin-slot.worldPosition.y+slot.size.y*.5f)>.001f || Mathf.Abs(r.center.x-slot.worldPosition.x)>.001f)
                        Warn(p,zone.zoneId,"moved from cell support");
                }
                else if(Vector2.Distance(sr.bounds.center,slot.worldPosition)>.001f) Warn(p,zone.zoneId,"moved from snap centre");
                foreach(var other in visible)
                {
                    // Irregular masks can legally share bounding rectangles.
                    if(slot.grid!=null && slot.grid==other.Placement.grid) continue;
                    var a=slot;
                    a.ink=r;
                    var b=other.Placement;
                    b.ink=PlacementGeometry.Visible(other.GetComponent<SpriteRenderer>());
                    if(PlacementGeometry.Conflict(a,b))
                        Warn(p,zone.zoneId,$"overlaps {other.name} id={other.GetEntityId()}");
                }
                visible.Add(p);
            }
            foreach(var decor in Object.FindObjectsByType<RoomDecorDisplay>())
            {
                if(decor.gameObject.scene!=scene) continue;
                foreach(var piece in decor.Displayed)
                {
                    Track("decor/"+piece.Id,piece.Root);
                    if(settled && !decor.CanSave(piece)) Warn(piece.Root,piece.Support.ToString(),"unsupported or conflicting decor, original retained");
                }
            }
            foreach(var canvas in Object.FindObjectsByType<Canvas>())
                if(canvas.gameObject.scene==scene && canvas.isRootCanvas &&
                    (canvas.renderMode==RenderMode.WorldSpace || canvas.sortingOrder<RoomOrder.Ui))
                    Warn(canvas,"HUD","check canvas mode and sorting");
            return issues;
        }
    }
}
#endif
