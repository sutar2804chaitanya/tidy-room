using UnityEngine;

namespace TidyRoom.UI
{
    internal enum Sticker { Coin, Shop, Album, Settings, Trophy, Missions, Clue, Gift,
        Music, Sound, Vibration, Bulb, Clean, Home, Star, Toys }
    internal enum Prop { Bin, Mud, Dust, Rug, Poster, Chair, Table, Lamp, Flowers }
    internal enum Pose { Sit, Jump, Crouch, Wave }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class RoomSprites
    {
        static Texture2D icons, props, cat;
        static readonly Sprite[] cache = new Sprite[29];
        static readonly int[] columns = { 0, 312, 627, 937, 1254 };
        static readonly int[] rows = { 0, 326, 628, 935, 1254 };
        static readonly RectInt[] poses = {
            new RectInt(89,30,450,564), new RectInt(677,2,481,595),
            new RectInt(67,700,534,505), new RectInt(695,609,480,624)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSheets()
        {
            icons=props=cat=null;
            halo=null;
            System.Array.Clear(cache,0,cache.Length);
        }

        public static Sprite Get(Sticker sticker)
        {
            int n = (int)sticker, x = n % 4, y = n / 4;
            if (!cache[n])
            {
                if(sticker==Sticker.Star || sticker==Sticker.Coin)
                    return cache[n]=Resources.Load<Sprite>(sticker==Sticker.Star ? "Tidy/star_badge" : "Tidy/coin_house");
                if (!icons) icons = Resources.Load<Texture2D>("Tidy/StickerBook");
                cache[n] = Cut(icons, columns[x], rows[y], columns[x+1], rows[y+1], false);
            }
            return cache[n];
        }

        public static Sprite Get(Prop prop)
        {
            int n = (int)prop, x = n % 3 * 418, y = n / 3 * 418;
            if (!cache[16+n])
            {
                if (!props) props = Resources.Load<Texture2D>("Tidy/RoomGoods");
                cache[16+n] = Cut(props, x, y, x+418, y+418, false);
            }
            return cache[16+n];
        }

        public static Sprite Get(Pose pose)
        {
            int n = (int)pose;
            if (!cache[25+n])
            {
                if (!cat) cat = Resources.Load<Texture2D>("Tidy/Sprig");
                var r = poses[n];
                cache[25+n] = Cut(cat, r.x, r.y, r.xMax, r.yMax, true);
            }
            return cache[25+n];
        }

        // Source rectangles use top-left coordinates at original resolution.
        static Sprite Cut(Texture2D atlas, int x0, int y0, int x1, int y1, bool feet)
        {
            float sx = atlas.width / 1254f, sy = atlas.height / 1254f;
            var rect = new Rect(Mathf.Round((x0+2)*sx), Mathf.Round((1254-y1+2)*sy),
                Mathf.Round((x1-x0-4)*sx), Mathf.Round((y1-y0-4)*sy));
            var pivot = feet ? new Vector2(.5f,.03f) : Vector2.one*.5f;
            return Sprite.Create(atlas, rect, pivot, feet ? 485*sx : rect.width, 0, SpriteMeshType.FullRect);
        }

        public static SpriteRenderer Shadow(Transform parent,float width,float height,float y,int order)
        {
            var shadow = new GameObject("Soft shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(parent,false);
            shadow.transform.localPosition=new Vector3(.045f,y,.02f);
            shadow.transform.localScale=new Vector3(width,height,1);
            shadow.sprite=Halo;
            shadow.color=new Color(.23f,.10f,.085f,.42f);
            shadow.sortingOrder=order;
            return shadow;
        }

        static Sprite halo;
        public static Sprite Halo
        {
            get
            {
                if (halo) return halo;
                var tex = new Texture2D(64,64,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
                for (int y=0;y<64;y++)
                for (int x=0;x<64;x++)
                {
                    float d = Mathf.Clamp01(1 - new Vector2(x-31.5f,y-31.5f).sqrMagnitude/960);
                    tex.SetPixel(x,y,new Color(1,1,1,d*d*d));
                }
                tex.Apply(false,true);
                return halo = Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
            }
        }
    }
}
