using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    // Small, shared UI silhouettes drawn in normalized coordinates.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static partial class RoomArt
    {
        public static readonly Color Ink = new Color32(94,52,42,255);
        public static readonly Color Cream = new Color32(255,248,220,255);
        public static readonly Color Gold = new Color32(255,192,43,255);
        public static readonly Color Green = new Color32(32,133,95,255);
        static readonly Dictionary<string,Sprite> icons = new Dictionary<string,Sprite>();

        // Reset references only. The palette and vector definitions are immutable.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetViewCache()
        {
            icons.Clear();
            bold=regular=null;
            pattern=null;
        }

        static bool Shape(string id, float x, float y)
        {
            float a = Mathf.Abs(x), b = Mathf.Abs(y);
            bool Dot(float u, float v, float r) => (x-u)*(x-u)+(y-v)*(y-v)<r*r;
            switch (id)
            {
                case "play": return x>-.46f && x<.76f-1.66f*b;
                case "check": return x>-.8f && x<.8f && Mathf.Abs(y+.52f-Mathf.Abs(x+.22f))<.19f;
                case "lock": return (a<.65f && y>-.75f && y<.2f && !Dot(0,-.24f,.14f)) ||
                    (y>0 && Dot(0,.29f,.49f) && !Dot(0,.29f,.28f));
                case "crown": return a<.85f && y>-.62f && y<.62f && y<Mathf.Abs(a-.43f)*1.65f;
                case "paw": return Dot(0,-.28f,.42f)||Dot(.29f,-.42f,.28f)||Dot(-.29f,-.42f,.28f)||
                    Dot(-.6f,.17f,.19f)||Dot(.6f,.17f,.19f)||Dot(.23f,.53f,.2f)||Dot(-.23f,.53f,.2f);
                case "star":
                    float angle = Mathf.Repeat(Mathf.Atan2(x,y)+Mathf.PI/5,Mathf.PI*.4f)-Mathf.PI/5;
                    return Mathf.Sqrt(x*x+y*y) * Mathf.Cos(1.04f-Mathf.Abs(angle)) < .49f;
                case "round": return new Vector2(Mathf.Max(0,a-.48f),Mathf.Max(0,b-.48f)).sqrMagnitude < .2704f;
                default: return Dot(0,0,.99f);
            }
        }

        // All of the frequently interleaved borders, badges and controls
        // share one small texture. Keep a two-pixel gutter for bilinear sampling.
        static readonly string[] shapes={"round","dot","play","check","lock","star","crown","paw"};
        static void CreateIconSheet()
        {
            const int cell=128, side=124, width=4*cell, height=2*cell;
            var sheet=new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name="Room controls", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
            };
            var pixels=new Color32[width*height];
            for(int index=0;index<shapes.Length;index++)
            {
                int left=index%4*cell+2, bottom=index/4*cell+2;
                string id=shapes[index];
                for(int y=0;y<side;y++)
                for(int x=0;x<side;x++)
                {
                    float u=(x-61.5f)/62f, v=(y-61.5f)/62f;
                    pixels[(bottom+y)*width+left+x]=new Color32(255,255,255,Shape(id,u,v)?(byte)255:(byte)0);
                }
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            for(int i=0;i<shapes.Length;i++)
            {
                var rect=new Rect(i%4*cell+2,i/4*cell+2,side,side);
                var sprite=Sprite.Create(sheet,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
                    new Vector4(34,34,34,34));
                sprite.name=shapes[i];
                icons[shapes[i]]=sprite;
            }
        }

        public static Sprite Icon(string id)
        {
            if(id=="star") return RoomSprites.Get(Sticker.Star);
            if(id=="coin") return RoomSprites.Get(Sticker.Coin);
            if (!icons.TryGetValue("dot",out var dot) || !dot) CreateIconSheet();
            return icons.TryGetValue(id,out var icon) ? icon : icons["dot"];
        }

        public static Image Pic(Transform parent,string id,float x,float y,float w,float h,Color color)
        {
            var img = new GameObject(id,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent,false);
            img.rectTransform.anchoredPosition = new Vector2(x,y);
            img.rectTransform.sizeDelta = new Vector2(w,h);
            img.color=color;
            img.sprite=Icon(id=="photo"||id=="picture"?"dot":id);
            if(id=="round") img.type=Image.Type.Sliced;
            img.raycastTarget=false;
            return img;
        }

        public static TMP_Text Text(Transform parent,string text,float x,float y,float w,float h,float size,Color color)
        {
            var label = new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent,false);
            label.rectTransform.anchoredPosition=new Vector2(x,y);
            label.rectTransform.sizeDelta=new Vector2(w,h);
            label.text=text;
            Style(label,size,color);
            return label;
        }

    }
}
