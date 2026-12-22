using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    // Small, shared UI silhouettes drawn in normalized coordinates.
    internal static class RoomArt
    {
        public static readonly Color Ink = new Color32(105,57,48,255);
        public static readonly Color Cream = new Color32(255,248,220,255);
        public static readonly Color Gold = new Color32(255,192,43,255);
        public static readonly Color Green = new Color32(54,175,111,255);
        static readonly Dictionary<string,Sprite> icons = new Dictionary<string,Sprite>();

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
                case "round": return new Vector2(Mathf.Max(0,a-.72f),Mathf.Max(0,b-.72f)).sqrMagnitude < .0784f;
                default: return Dot(0,0,.99f);
            }
        }

        public static Sprite Icon(string id)
        {
            if (icons.TryGetValue(id,out var sprite) && sprite) return sprite;
            var tex = new Texture2D(128,128,TextureFormat.RGBA32,false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
                tex.SetPixel(x,y,Shape(id,(x-63.5f)/64,(y-63.5f)/64)?Color.white:new Color(1,1,1,0));
            tex.Apply(false,true);
            return icons[id] = Sprite.Create(tex,new Rect(0,0,128,128),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
        }

        public static Image Pic(Transform parent,string id,float x,float y,float w,float h,Color color)
        {
            var img = new GameObject(id,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent,false);
            img.rectTransform.anchoredPosition = new Vector2(x,y);
            img.rectTransform.sizeDelta = new Vector2(w,h);
            img.color=color;
            img.sprite=Icon(id);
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
            label.fontStyle=FontStyles.Bold;
            label.color=color;
            label.alignment=TextAlignmentOptions.Center;
            label.enableAutoSizing=true;
            label.fontSizeMin=size*.62f;
            label.fontSizeMax=size;
            label.raycastTarget=false;
            return label;
        }

        public static Sprite MonoPhoto(Sprite photo)
        {
            string key="grey-"+photo.name;
            if(icons.TryGetValue(key,out var cached) && cached) return cached;
            var tmp=RenderTexture.GetTemporary(256,384);
            var previous=RenderTexture.active;
            Graphics.Blit(photo.texture,tmp);
            RenderTexture.active=tmp;
            var tex=new Texture2D(256,384,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,256,384),0,0);
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(tmp);
            var pixels=tex.GetPixels();
            for(int i=0;i<pixels.Length;i++)
            {
                float g=.16f+pixels[i].grayscale*.74f;
                pixels[i]=new Color(g,g,g);
            }
            tex.SetPixels(pixels);
            tex.Apply(false,true);
            return icons[key]=Sprite.Create(tex,new Rect(0,0,256,384),Vector2.one*.5f);
        }
    }
}
