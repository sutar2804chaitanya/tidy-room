using UnityEditor;
using UnityEngine;
using Core.DragDrop;
using TidyRoom.Gameplay;

namespace TidyRoom.Editor
{
    internal static class PlacementGizmos
    {
        const string Menu="Tidy Room/Placement/Show placement gizmos";
        [MenuItem(Menu)]
        static void Toggle()
        {
            SessionState.SetBool(Menu,!SessionState.GetBool(Menu,false));
            SceneView.RepaintAll();
        }
        [MenuItem(Menu,true)]
        static bool Check() { UnityEditor.Menu.SetChecked(Menu,SessionState.GetBool(Menu,false)); return true; }

        [MenuItem("Tidy Room/Placement/Validate active room")]
        static void Validate()
        {
            var level=Object.FindAnyObjectByType<LevelManager>();
            if(!Application.isPlaying || !level) { Debug.Log("Enter Play Mode in 01_Gameplay to inspect room instances."); return; }
            Debug.Log($"[Placement] {PlacementAudit.Validate(level,level.ItemsPlaced==level.TotalItems)} issue(s)");
        }

        static void Box(Rect r,Color color)
        {
            Gizmos.color=color;
            Gizmos.DrawWireCube(r.center,r.size);
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void Draw(LevelManager level,GizmoType type)
        {
            if(!Application.isPlaying || !SessionState.GetBool(Menu,false)) return;
            var selected=Selection.activeGameObject ? Selection.activeGameObject.GetComponent<DraggableItem2D>() : null;
            foreach(var zone in Object.FindObjectsByType<DropZone2D>())
            {
                bool valid=!selected || zone.Accepts(selected);
                Box(zone.Grid?.Bounds ?? zone.Bounds,valid?Color.green:Color.red);
                Gizmos.color=Color.yellow;
                if(zone.Surface?.lines!=null) foreach(var line in zone.Surface.lines)
                {
                    for(int i=0;i<line.count;i++)
                    {
                        var x=line.x+line.Width*(i+.5f);
                        var y=line.Height(x);
                        Box(new Rect(x-line.Width*.5f,y-(line.mounted?line.clearance*.5f:0),line.Width,line.clearance),
                            valid && (!selected || line.Allows(selected.OriginalArt.name))?Color.green:Color.red);
                    }
                    Gizmos.color=Color.yellow;
                    Gizmos.DrawLine(new Vector3(line.x,line.y),new Vector3(line.endX,line.endY));
                }
            }
            var all=Object.FindObjectsByType<DraggableItem2D>();
            foreach(var p in all)
            {
                var sr=p.GetComponent<SpriteRenderer>();
                if(!sr) continue;
                var ink=PlacementGeometry.Visible(sr);
                bool overlap=false;
                if(p.IsPlaced && p.Placement.grid==null)
                    foreach(var other in all)
                        if(other!=p && other.IsPlaced && PlacementGeometry.Conflict(p.Placement,other.Placement)) overlap=true;
                Gizmos.color=Color.gray;
                Gizmos.DrawWireCube(sr.bounds.center,sr.bounds.size);
                Box(ink,overlap?Color.red:Color.cyan);
                Gizmos.color=Color.magenta;
                Gizmos.DrawSphere(p.transform.position,.035f);
                Gizmos.color=Color.yellow;
                Gizmos.DrawSphere(new Vector3(ink.center.x,p.Placement.mounted?ink.center.y:ink.yMin),.035f);
                var hit=p.GetComponent<BoxCollider2D>();
                if(hit && hit.enabled)
                {
                    Gizmos.color=Color.blue;
                    Gizmos.DrawWireCube(hit.bounds.center,hit.bounds.size);
                }
            }
            foreach(var display in Object.FindObjectsByType<RoomDecorDisplay>())
                foreach(var piece in display.Displayed)
                    if(piece.Root.gameObject.activeInHierarchy) Box(piece.Visible,display.CanSave(piece)?Color.cyan:Color.red);
        }
    }
}
