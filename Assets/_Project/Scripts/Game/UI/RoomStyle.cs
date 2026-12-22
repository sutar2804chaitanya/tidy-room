using Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    internal static partial class RoomArt
    {
        public static readonly Color Peach = new Color32(255,207,172,255);
        public static readonly Color Blush = new Color32(255,228,198,255);
        public static readonly Color Mint = new Color32(171,235,206,255);
        public static readonly Color Coral = new Color32(255,159,123,255);
        public static readonly Color Honey = new Color32(255,212,92,255);
        public static readonly Color Lilac = new Color32(220,205,255,255);
        static TMP_FontAsset bold, regular;

        static TMP_FontAsset LoadFont(string weight)
        {
            var font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Tidy/Baloo2-"+weight));
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,!?/' -+&()%:é");
            return font;
        }

        public static void Style(TMP_Text label, float size, Color color, bool body = false)
        {
            if (body && !regular) regular = LoadFont("SemiBold");
            if (!body && !bold) bold = LoadFont("ExtraBold");
            label.font = body ? regular : bold;
            label.fontStyle = FontStyles.Normal;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .68f;
            label.fontSizeMax = size;
            label.fontSize = size;
            label.lineSpacing = -14;
            label.raycastTarget = false;
        }

        public static void Place(Transform element, float x, float y, float w, float h, float anchorY = .5f)
        {
            var r = (RectTransform)element;
            r.anchorMin = r.anchorMax = new Vector2(.5f, anchorY);
            r.pivot = Vector2.one*.5f;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
        }

        public static void FitLabel(TMP_Text text, float x, float y, float w, float h, float size, bool body = false)
        {
            Place(text.transform,x,y,w,h);
            Style(text,size,Ink,body);
        }

        public static Image Art(Transform parent, Sprite sprite, float x, float y, float width, float height)
        {
            var img = Pic(parent,"dot",x,y,width,height,Color.white);
            img.name = "Sticker";
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        public static Image Badge(Transform parent, Sticker icon, float x, float y, float size) =>
            Art(parent,RoomSprites.Get(icon),x,y,size,size);

        public static Image Surface(Transform t, Color color, bool touch = false)
        {
            var img = t.GetComponent<Image>();
            if (!img) img = t.gameObject.AddComponent<Image>();
            img.sprite = Icon("round");
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = touch;
            return img;
        }

        public static Transform Card(Transform root, float x, float y, float w, float h, Color color, float border=7)
        {
            Pic(root,"round",x,y-12,w+4,h,new Color(.34f,.14f,.12f,.22f));
            var frame = Pic(root,"round",x,y,w,h,Ink);
            frame.name = "Frame";
            var face = Pic(frame.transform,"round",0,2,w-2*border,h-2*border-4,color);
            face.name = "Paper";
            return face.transform;
        }

        public static void Tape(Transform root, float x, float y, float angle)
        {
            var strip = Pic(root,"round",x,y,152,45,new Color32(255,156,118,236));
            strip.pixelsPerUnitMultiplier=4;
            strip.transform.localRotation = Quaternion.Euler(0,0,angle);
            for (int i=-2;i<=2;i++) Pic(strip.transform,"dot",i*28,0,11,11,new Color(1,1,.81f,.67f));
        }

        public static Transform Modal(GameObject panel, float width, float height)
        {
            var shade = panel.GetComponent<Image>();
            shade.sprite = null;
            shade.color = new Color(.115f,.051f,.11f,.74f);
            shade.raycastTarget = true;
            // The shade extends past the notch. Its children stay safe-area centred.
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = -Vector2.one*540;
            rect.offsetMax = Vector2.one*540;
            var paper = Card(rect,0,0,width,height,Cream,10);
            Tape(paper,-width*.31f,height*.49f,11);
            Tape(paper,width*.31f,height*.49f,-11);
            return paper;
        }

        public static void Dress(Button b, string title, float x, float y, float w, float h, Color fill,
            float size = 42, float anchorY = .5f)
        {
            Place(b.transform,x,y,w,h,anchorY);
            b.transition = Selectable.Transition.None;
            b.targetGraphic = Surface(b.transform,Ink,true);
            var face = Pic(b.transform,"round",0,4,w-13,h-20,fill);
            face.name = "ButtonFace";
            face.transform.SetAsFirstSibling();
            face.pixelsPerUnitMultiplier = 1.2f;
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (!label) label = Text(b.transform,title,0,4,w-24,h-14,size,Ink);
            label.text = title;
            FitLabel(label,0,4,w-18,h-14,size);
            if (fill==Green || fill==Ink) label.color=Color.white;
            if (!b.TryGetComponent<UIButtonBounce>(out _)) b.gameObject.AddComponent<UIButtonBounce>();
        }

        // Keep the original scene controls and their serialized actions.
        public static void Switch(Toggle toggle, string copy, Sprite art, float y, float width = 795)
        {
            var root = toggle.transform;
            Place(root,0,y,width,148);
            foreach (Transform child in root) child.gameObject.SetActive(false);
            toggle.transition=Selectable.Transition.None;
            toggle.graphic=null;
            toggle.targetGraphic=Surface(root,Blush,true);
            if (art) Art(root,art,-width*.5f+91,0,130,130);
            var text=Text(root,copy,-27,0,width-390,122,49,Ink);
            text.alignment=TextAlignmentOptions.MidlineLeft;
            SwitchTrack(toggle, width*.5f-126);
        }

        public static void SwitchTrack(Toggle toggle, float x)
        {
            var track=Pic(toggle.transform,"round",x,0,181,100,Ink);
            var face=Pic(track.transform,"round",0,1,169,86,Green);
            var knob=Pic(track.transform,"dot",0,1,79,79,Cream);
            var check=Pic(knob.transform,"check",0,0,57,57,Green);
            var dash=Pic(knob.transform,"round",0,0,38,10,Ink);
            void Sync(bool on)
            {
                face.color = on ? Green : new Color32(185,147,131,255);
                knob.rectTransform.anchoredPosition = new Vector2(on?42:-42,1);
                check.enabled=on;
                dash.enabled=!on;
            }
            Sync(toggle.isOn);
            toggle.onValueChanged.AddListener(on=> { Sync(on); Core.Audio.AudioManager.Instance?.Tap(); });
        }

        static Texture2D pattern;
        public static void Wallpaper(Transform root)
        {
            var img = root.GetComponent<Image>();
            if (img) img.enabled=false;
            if (!pattern)
            {
                pattern = new Texture2D(256,256,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Repeat};
                for(int y=0;y<256;y++)
                for(int x=0;x<256;x++)
                {
                    int row=y/128;
                    float u=(Mathf.Repeat(x+63*row,128)-64)/29;
                    float v=(y%128-64)/29f;
                    float slant=row==0?.36f:-.36f;
                    bool paw=Shape("paw",u*.93f-v*slant,v*.93f+u*slant);
                    pattern.SetPixel(x,y,paw?Color.Lerp(Peach,Cream,.35f):Peach);
                }
                pattern.Apply(false,true);
            }
            var wall=new GameObject("Wallpaper",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            wall.transform.SetParent(root,false);
            Place(wall.transform,0,0,4400,4950);
            wall.texture=pattern;
            wall.uvRect=new Rect(0,0,8,9);
            wall.transform.SetAsFirstSibling();
            wall.raycastTarget=true;
        }

        public static void Heading(TMP_Text text, Sticker icon, string title, float y)
        {
            FitLabel(text,50,y,790,132,82);
            text.text=title;
            Badge(text.transform.parent,icon,-400,y,157);
        }

        public static Button Existing(Transform parent, string name, string title, float x, float y, float width, float height, Color fill, float size=42)
        {
            var button=parent.Find(name).GetComponent<Button>();
            Dress(button,title,x,y,width,height,fill,size);
            return button;
        }

        public static Button ActionButton(Transform parent, string id, string title, float x, float y, float w,
            float h, Color fill, UnityEngine.Events.UnityAction click, float size = 42)
        {
            var bg = Pic(parent,"round",x,y,w,h,Ink);
            bg.name = id;
            var b = bg.gameObject.AddComponent<Button>();
            Dress(b,title,x,y,w,h,fill,size);
            b.onClick.AddListener(click);
            return b;
        }
    }
}
