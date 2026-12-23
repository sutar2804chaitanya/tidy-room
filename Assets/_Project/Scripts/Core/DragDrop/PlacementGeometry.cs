using System;
using System.Collections.Generic;
using TidyRoom.Data;
using UnityEngine;

namespace Core.DragDrop
{
    public enum SupportKind { Free, Floor, Table, Shelf, Wall, Container, Furniture }

    [Serializable]
    public class SupportLine
    {
        public float x,y,endX,endY;
        public int count;
        public float clearance,rotation;
        public string[] art;
        public string label;
        public bool mounted, layered;
        public int depth;
        public bool Allows(string name) => art==null || art.Length==0 || Array.IndexOf(art,name)>=0;
        public float Width => (endX-x)/count;
        public float Height(float at) => Mathf.Lerp(y,endY,Mathf.InverseLerp(x,endX,at));
    }

    [Serializable]
    public class SupportSurface
    {
        public int room,mask;
        public string zone,kind;
        public SupportLine[] lines;
        public SupportKind Kind => Enum.TryParse(kind,out SupportKind k) ? k : SupportKind.Free;
        public bool Allows(ItemCategory category) => (mask & (1 << (int)category))!=0;
    }

    [Serializable]
    public class DisplaySize
    {
        public string id;
        // Longest visible edge, in orthographic room units.
        public float target,minimum;
    }

    public static class RoomOrder
    {
        public const int Messy=-20,Clean=-19,Rug=-17,Poster=-15,Chair=-11,Table=-9,Lamp=-7,Lights=-5;
        public const int Target=1,Bin=2,Tray=10,Stains=20,Memory=22,Light=23,Preview=28,Drag=30,Pet=34,Ui=300;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlacementGeometry
    {
        [Serializable] class Ink { public string id; public float left,bottom,right,top; public float[] foot; }
        [Serializable] class Atlas { public Ink[] sprites; }
        [Serializable] class Catalog { public SupportSurface[] surfaces; public DisplaySize[] sizes; }
        static readonly Dictionary<string,Ink> ink=new Dictionary<string,Ink>();
        static SupportSurface[] surfaces;
        static readonly Dictionary<string,DisplaySize> sizes=new();
        public static DisplaySize SizeFor(string id) => sizes.TryGetValue(id,out var size) ? size : null;

        // Depth overlap is opt-in on BOTH rows of the same furniture. A front
        // item can hide the foot of a back pillow, never its center or face.
        public static bool Conflict(SlotPlacement a,SlotPlacement b)
        {
            if(!Overlaps(a.ink,b.ink)) return false;
            if(a.owner==null || a.owner!=b.owner || a.support?.layered!=true ||
                b.support?.layered!=true || a.sortingOrder==b.sortingOrder) return true;
            var front=a.sortingOrder>b.sortingOrder?a.ink:b.ink;
            var back=a.sortingOrder>b.sortingOrder?b.ink:a.ink;
            return front.yMin>=back.yMin || front.yMax>back.center.y;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { ink.Clear(); sizes.Clear(); surfaces=null; }

        public static SupportSurface Lookup(int room,string zone)
        {
            if(surfaces==null)
            {
                var data=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Tidy/Supports").text);
                surfaces=data.surfaces;
                if(data.sizes!=null) foreach(var size in data.sizes) sizes.Add(size.id,size);
            }
            foreach(var s in surfaces) if(s.room==room && s.zone==zone) return s;
            return null;
        }

        // Normalized source pixels survive atlas packing and texture downsampling.
        public static Bounds InkBounds(Sprite sprite,string key=null)
        {
            if(ink.Count==0)
                foreach(var entry in JsonUtility.FromJson<Atlas>(Resources.Load<TextAsset>("Tidy/InkBounds").text).sprites)
                    ink.Add(entry.id,entry);
            var b=sprite.bounds;
            if(!ink.TryGetValue(key ?? sprite.name,out var m)) return b;
            var min=b.min;
            var size=b.size;
            b.SetMinMax(min+Vector3.Scale(size,new Vector3(m.left,m.bottom,0)),
                min+Vector3.Scale(size,new Vector3(m.right,m.top,1)));
            return b;
        }

        public static Rect Project(Bounds b,Vector3 pivot,Quaternion rotation,Vector3 scale)
        {
            var center=pivot+rotation*Vector3.Scale(b.center,scale);
            var x=rotation*Vector3.right*(b.size.x*scale.x);
            var y=rotation*Vector3.up*(b.size.y*scale.y);
            var size=new Vector2(Mathf.Abs(x.x)+Mathf.Abs(y.x),Mathf.Abs(x.y)+Mathf.Abs(y.y));
            return new Rect((Vector2)center-size*.5f,size);
        }

        public static float[] Foot(string key) => ink.TryGetValue(key,out var entry) ? entry.foot : null;

        // Keep conservative side and top bounds. Only the lower edge needs
        // silhouette contact when an upright prop leans on its support.
        public static Rect ProjectInk(Bounds b,float[] foot,Vector3 pivot,Quaternion rotation,Vector3 scale)
        {
            var rect=Project(b,pivot,rotation,scale);
            if(foot==null || foot.Length<4) return rect;
            float dx=(rotation*Vector3.right).y*scale.x;
            float dy=(rotation*Vector3.up).y*scale.y;
            if(Mathf.Abs(dx)<.00001f || dy<=.00001f) return rect;
            float y=pivot.y+dx*b.min.x+dy*b.min.y;
            dx*=b.size.x;
            dy*=b.size.y;
            float low=float.PositiveInfinity;
            for(int i=0;i+1<foot.Length;i+=2)
                low=Mathf.Min(low,dx*foot[i]+dy*foot[i+1]);
            rect.yMin=y+low;
            return rect;
        }

        public static Rect Visible(SpriteRenderer sr,string key=null)
        {
            var t=sr.transform;
            return ProjectInk(InkBounds(sr.sprite,key),Foot(key ?? sr.sprite.name),t.position,t.rotation,t.lossyScale);
        }

        public static bool Contains(Rect area,Rect r,float tolerance=.001f) =>
            r.xMin>=area.xMin-tolerance && r.yMin>=area.yMin-tolerance &&
            r.xMax<=area.xMax+tolerance && r.yMax<=area.yMax+tolerance;

        public static bool Overlaps(Rect a,Rect b,float tolerance=.001f) =>
            Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin)>tolerance &&
            Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin)>tolerance;

        public static Vector3 Pointer(Camera camera,Vector2 screen,float z)
        {
            var ray=camera.ScreenPointToRay(screen);
            var plane=new Plane(Vector3.forward,new Vector3(0,0,z));
            return plane.Raycast(ray,out var distance) ? ray.GetPoint(distance) : camera.transform.position;
        }
    }
}
