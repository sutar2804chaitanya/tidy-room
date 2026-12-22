using System;
using System.Collections.Generic;
using UnityEngine;
using TidyRoom.UI;

namespace TidyRoom.Gameplay
{
    [Serializable]
    public class RoomDecorVisual
    {
        public string decorId;
        public string displayName;
        public Vector2 position;
        public Vector2 size = new Vector2(1.0f, 1.0f);
        public Color placeholderColor = new Color(0.95f, 0.85f, 0.35f);
        public Sprite sprite;
    }

    public sealed class RoomDecorDisplay : MonoBehaviour
    {
        [SerializeField] List<RoomDecorVisual> decorVisuals = new List<RoomDecorVisual>();
        string levelId;
        readonly List<Piece> displayed = new List<Piece>(6);
        readonly List<SpriteRenderer> glows = new List<SpriteRenderer>(10);

        public sealed class Piece
        {
            public readonly string Id;
            public readonly Transform Root;
            public readonly Vector2 Size;
            public Piece(string id,Transform root,Vector2 size)
            {
                Id=id;
                Root=root;
                Size=size;
            }

            // Coordinates are in the stable central part of the room, so a
            // position stays reachable on the next device and in the album.
            public void Place(Vector2 p)
            {
                float x=3.02f-Size.x*.5f, y=3.01f-Size.y*.5f;
                Root.position=new Vector3(Mathf.Clamp(p.x,-x,x),Mathf.Clamp(p.y,-y,y),.4f);
            }

            public bool Contains(Vector2 p)
            {
                var d=p-(Vector2)Root.position;
                return Mathf.Abs(d.x)<Size.x*.49f && Mathf.Abs(d.y)<Mathf.Max(.42f,Size.y*.46f);
            }
        }

        private bool binOnRight;
        private bool bathTub;
        private Vector2 posterPosition;
        public void Initialize(string room, bool hasRightBin, bool hasTub, Vector2 wallAnchor)
        {
            posterPosition=wallAnchor;
            bathTub=hasTub;
            binOnRight=hasRightBin;
            levelId=room;
            RefreshDecor();
            // Furniture arrives at the reveal, leaving every puzzle target and
            // keepsake unobstructed, even after the player rearranges a room.
            foreach(var piece in displayed) piece.Root.gameObject.SetActive(false);
        }

        public void Reveal(float t)
        {
            float phase=Mathf.SmoothStep(0,1,t);
            foreach (var piece in displayed)
            {
                if (!piece.Root.gameObject.activeSelf) piece.Root.gameObject.SetActive(true);
                float s=phase+.17f*Mathf.Sin(phase*Mathf.PI);
                piece.Root.localScale=new Vector3(s,s,1);
            }
        }

        public void RefreshDecor()
        {
            foreach (var piece in displayed) Destroy(piece.Root.gameObject);
            displayed.Clear();
            glows.Clear();
            var pm=ProgressionManager.Instance;
            if (!pm) return;
            // Draw the carpet below small furniture. Original shop IDs and
            // equipment state are retained for existing players.
            Show("cozy_rug",Prop.Rug,new Vector2(0,-2.48f),new Vector2(3.12f,1.02f),-17);
            Show("wall_poster",Prop.Poster,posterPosition,new Vector2(.96f,.96f),-15);
            Show("reading_chair",Prop.Chair,bathTub ? new Vector2(-1.36f,-2.30f) : new Vector2(binOnRight ? -2.12f : 2.12f,-2.20f),new Vector2(1.42f,1.42f),-11);
            Show("flower_table",Prop.Table,bathTub ? new Vector2(.89f,-2.39f) : new Vector2(binOnRight ? 1.1f : -1.1f,-2.17f),new Vector2(1.12f,1.12f),-9);
            Show("reading_lamp",Prop.Lamp,bathTub ? new Vector2(1.51f,-1.80f) : new Vector2(binOnRight ? -1.05f : .99f,-1.85f),new Vector2(.96f,1.25f),-7);
            Show("fairy_lights",Prop.Lamp,new Vector2(0,2.72f),new Vector2(4.88f,.56f),-5);

            void Show(string id, Prop prop, Vector2 origin, Vector2 size, int order)
            {
                if (!pm.Data.equippedDecorIds.Contains(id)) return;
                var root = new GameObject("Decor_"+id).transform;
                root.SetParent(transform,false);
                var visual=decorVisuals.Find(v=>v.decorId==id);
                var piece=new Piece(id,root,size);
                piece.Place(pm.DecorLocation(levelId,id,origin));
                displayed.Add(piece);
                if (id=="fairy_lights")
                {
                    StringLights(root);
                    return;
                }
                Sprite art=visual!=null && visual.sprite ? visual.sprite : RoomSprites.Get(prop);
                float extent=Mathf.Max(size.x,size.y);
                var picture=Layer(root,"Furniture",art,Vector2.zero,extent,order);
                if (id=="cozy_rug") picture.transform.localScale=new Vector3(extent,1.53f,1);
                if (id=="reading_lamp") Glow(root,new Vector2(0,.24f),1.72f,order-1);
                if (id!="wall_poster")
                    RoomSprites.Shadow(root,extent*1.15f,.43f,id=="cozy_rug" ? -.17f : -extent*.34f,order-1);
            }
        }

        static SpriteRenderer Layer(Transform root,string name,Sprite sprite,Vector2 p,float width,int order)
        {
            var sr=new GameObject(name).AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            sr.sortingOrder=order;
            sr.transform.SetParent(root,false);
            sr.transform.localPosition=p;
            sr.transform.localScale=Vector3.one*(width/sprite.bounds.size.x);
            return sr;
        }

        void Glow(Transform root,Vector2 p,float width,int order)
        {
            var glow=Layer(root,"Warm halo",RoomSprites.Halo,p,width,order);
            glow.color=new Color(1,.77f,.28f,.53f);
            glows.Add(glow);
        }

        static Vector3 Cable(float t)
        {
            float u=(t<.5f ? t : 1-t)*2;
            return new Vector3((t-.5f)*4.48f,.35f-1.22f*u*(1-u),0);
        }

        void StringLights(Transform root)
        {
            var wire=root.gameObject.AddComponent<LineRenderer>();
            wire.useWorldSpace=false;
            wire.widthMultiplier=.026f;
            wire.positionCount=49;
            wire.sortingOrder=-5;
            wire.startColor=wire.endColor=new Color(.34f,.18f,.10f);
            for(int j=0;j<49;j++) wire.SetPosition(j,Cable(j/48f));
            for(int j=0;j<9;j++)
            {
                var p=Cable(j/8f)-Vector3.up*.173f;
                var bulb=Layer(root,"Star bulb",RoomSprites.Get(Sticker.Bulb),p,.46f,-4);
                bulb.transform.localRotation=Quaternion.Euler(0,0,(j%3-1)*7);
                if (j==0) wire.sharedMaterial=bulb.sharedMaterial;
                Glow(root,p-Vector3.up*.05f,1.13f,-6);
                RoomSprites.Shadow(bulb.transform,1.14f,1.28f,-.18f,-7);
            }
        }

        public void SetWarmth(float strength)
        {
            foreach (var glow in glows) glow.color=new Color(1,.83f,.41f,Mathf.Lerp(.4f,.94f,strength));
        }

        public Piece Hit(Vector2 p)
        {
            for(int i=displayed.Count-1;i>=0;i--)
                if(displayed[i].Root.gameObject.activeSelf && displayed[i].Contains(p)) return displayed[i];
            return null;
        }

        public void Save(Piece piece)
        {
            ProgressionManager.Instance?.MoveDecor(levelId,piece.Id,piece.Root.position);
        }
    }
}
