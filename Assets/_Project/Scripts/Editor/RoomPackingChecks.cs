using Core.DragDrop;
using Core.CameraTools;
using UnityEngine;
using System.Collections.Generic;

namespace TidyRoom.Editor
{
    public static partial class RoomFlowCheck
    {
        static System.Collections.IEnumerator CheckPacking()
        {
            var single=PackingGrid.Shape.Single;
            var bar=new PackingGrid.Shape(new[]{Vector2Int.zero,Vector2Int.right,Vector2Int.right*2});
            var elbow=new PackingGrid.Shape(new[]{Vector2Int.zero,Vector2Int.up,Vector2Int.right});
            var grid=new PackingGrid(new Rect(-2,-1,4,2),new Vector2Int(8,4));
            var owner=new object();
            Require(grid.Reserve(owner,Vector2Int.zero,elbow),"L reservation");
            Require(grid.Fits(Vector2Int.one,single) && !grid.Fits(Vector2Int.up,single),"L hole");
            Require(!grid.Reserve(new object(),Vector2Int.up,bar) && grid.Fits(Vector2Int.one,single),"Partial write on collision");
            Require(!grid.Fits(new Vector2Int(6,0),bar) && grid.Fits(new Vector2Int(6,0),bar.Clockwise()),"Rotation at edge");
            Require(!grid.Fits(new Vector2Int(-1,1),bar) && !grid.Fits(new Vector2Int(1,3),elbow),"Negative or top overflow");
            grid.Release(owner);
            Require(grid.Fits(Vector2Int.zero,bar),"Release did not restore cells");
            var cells=new List<Vector2Int>();
            for(int y=0;y<3;y++) for(int x=0;x<4;x++) cells.Add(new Vector2Int(x,y));
            var large=new PackingGrid.Shape(cells.ToArray());
            Require(grid.Reserve(owner,Vector2Int.zero,large) && grid.Fits(new Vector2Int(4,0),large)
                && !grid.Fits(new Vector2Int(3,0),large),"Adjacent large rectangles");
            grid.Release(owner);

            var cam=Camera.main;
            var layout=cam.GetComponent<CameraController2D>();
            var zoneObject=new GameObject("Packing test",typeof(BoxCollider2D),typeof(DropZone2D));
            var zone=zoneObject.GetComponent<DropZone2D>();
            zone.zoneId="packing";
            zone.Grid=grid;
            var texture=new Texture2D(48,16);
            var sprite=Sprite.Create(texture,new Rect(0,0,48,16),new Vector2(.2f,.75f),48);
            var go=new GameObject("Test bar");
            var renderer=go.AddComponent<SpriteRenderer>();
            renderer.sprite=sprite;
            go.AddComponent<BoxCollider2D>();
            var piece=go.AddComponent<DraggableItem2D>();
            piece.Initialize("bar","Bar",new List<string>{"packing"},true);
            piece.Zones=new List<DropZone2D>{zone};
            piece.SetFootprint(bar.Cells);
            piece.SetTraySlot(1);
            piece.Rotate90();
            var start=renderer.bounds.center;
            void Drag(Vector2 target,bool valid)
            {
                Physics2D.SyncTransforms();
                var grip=new Vector3(.1f,.12f,0);
                Require(piece.BeginDrag(cam.WorldToScreenPoint(renderer.bounds.center+grip)),"Off-centre pickup");
                piece.MoveDrag(cam.WorldToScreenPoint((Vector3)target+grip));
                Require(piece.PreviewValid==valid,"Wrong packing preview");
                piece.EndDrag();
                Require(piece.IsPlaced==valid,"Wrong packing result");
            }
            var target=grid.Center(new Vector2Int(7,0),bar.Clockwise().Size);
            var old=cam.targetTexture;
            foreach(var size in new[]{new Vector2Int(720,1280),new Vector2Int(1080,2400),new Vector2Int(1200,1600)})
            {
                var rt=RenderTexture.GetTemporary(size.x,size.y,16);
                cam.targetTexture=rt;
                layout.ApplyLayout(size.x,size.y,new Rect(0,0,size.x,size.y-40));
                Drag(target,true);
                Require(Vector2.Distance(piece.PlacedCenter,target)<.0001f,"Camera shifted cell");
                piece.UndoPlacement();
                piece.SetTraySlot(1);
                cam.targetTexture=old;
                RenderTexture.ReleaseTemporary(rt);
            }
            layout.ResetCamera();
            Drag(new Vector2(2.1f,0),false);
            float until=Time.time+.25f;
            while(Time.time<until) yield return null;
            Require(Vector3.Distance(renderer.bounds.center,start)<.001f,"Invalid drop moved tray pivot");
            grid.Reserve(owner,new Vector2Int(7,1),single);
            Drag(target,false);
            piece.SetTraySlot(1);
            grid.Release(owner);
            Drag(target,true);
            until=Time.time+.45f;
            while(Time.time<until) yield return null;
            Require(Vector2.Distance(renderer.bounds.center,target)<.001f &&
                Mathf.Abs(renderer.bounds.size.y-1.5f)<.001f,"Rotated bar visual fit");
            piece.UndoPlacement();
            piece.SetTraySlot(1);
            Drag(grid.Center(Vector2Int.zero,bar.Clockwise().Size),true);
            Require(grid.Fits(new Vector2Int(7,0),bar.Clockwise()),"Reposition left old cells blocked");
            piece.UndoPlacement();
            piece.SetTraySlot(1);
            for(int i=0;i<3;i++) piece.Rotate90();
            var mask=new Texture2D(2,2);
            mask.SetPixels(new[]{Color.white,Color.white,Color.white,Color.clear});
            mask.Apply();
            var lSprite=Sprite.Create(mask,new Rect(0,0,2,2),Vector2.one*.5f,2,0,SpriteMeshType.FullRect);
            renderer.sprite=lSprite;
            piece.SetFootprint(elbow.Cells);
            piece.SetTraySlot(1);
            Drag(grid.Center(Vector2Int.zero,elbow.Size),true);
            Require(grid.Reserve(owner,Vector2Int.one,single) && !grid.Fits(Vector2Int.right,single),
                "L-shaped sprite occupied the wrong cells");
            until=Time.time+.45f;
            while(Time.time<until) yield return null;
            Require(Vector2.Distance(renderer.bounds.center,piece.PlacedCenter)<.001f &&
                Vector2.Distance(renderer.bounds.size,Vector2.one)<.001f,"L-shaped sprite bounds");
            go.SetActive(false);
            zoneObject.SetActive(false);
            Object.Destroy(go);
            Object.Destroy(zoneObject);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            Object.Destroy(lSprite);
            Object.Destroy(mask);
            Debug.Log("[FlowCheck] PASS packing bounds, adjacent cells, L hole, collision, rotated bar, offset pivot, invalid return, undo and reposition at three sizes");
        }
    }
}
