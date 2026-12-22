using UnityEngine;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    /// <summary>One draggable photograph. The handle and the whole picture can be swiped.</summary>
    internal sealed class PhotoWipe
    {
        readonly RawImage before, after;
        readonly RectTransform reveal;
        readonly Slider slider;
        const float Split=.41f;
        readonly Image beforeTag, afterTag;
        readonly RectTransform grip;
        readonly float side;
        public readonly GameObject Root;

        public PhotoWipe(Transform parent, string name, float y, float side, Slider existing = null)
        {
            var rim = Pic(parent,"round",0,y,side+20,side+20,Ink);
            Root = rim.gameObject;
            Root.name = "PhotoFrame";
            this.side=side;
            after = NewPhoto(rim.transform,name,side);
            reveal = new GameObject("Reveal",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            reveal.SetParent(after.transform,false);
            reveal.anchorMin = Vector2.zero;
            reveal.anchorMax = Vector2.one;
            reveal.sizeDelta = Vector2.zero;
            before = NewPhoto(reveal,"Before",side);
            before.rectTransform.anchorMin = before.rectTransform.anchorMax =
                before.rectTransform.pivot = new Vector2(0,.5f);
            before.rectTransform.anchoredPosition = Vector2.zero;

            slider = existing ? existing : new GameObject("PhotoSlider",typeof(RectTransform),typeof(Slider)).GetComponent<Slider>();
            slider.transform.SetParent(rim.transform,false);
            Place(slider.transform,0,0,side,side);
            foreach (Transform child in slider.transform) child.gameObject.SetActive(false);
            var hitArea = slider.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;
            var line = Pic(slider.transform,"round",0,0,10,0,Cream);
            line.type = Image.Type.Simple;
            line.raycastTarget = true;
            slider.transition = Selectable.Transition.None;
            slider.handleRect = line.rectTransform;
            slider.targetGraphic = line;
            var knob = Pic(line.transform,"dot",0,-side*.17f,102,102,Ink);
            grip=knob.rectTransform;
            knob.raycastTarget = true;
            Pic(knob.transform,"dot",0,2,87,87,Honey);
            Pic(knob.transform,"play",19,2,38,48,Ink);
            Pic(knob.transform,"play",-19,2,38,48,Ink).transform.localRotation = Quaternion.Euler(0,0,180);
            beforeTag=Tag("Before",-side*.5f+119,1);
            afterTag=Tag("After",side*.5f-119,0);
            slider.onValueChanged.AddListener(SetReveal);
        }

        Image Tag(string text, float x, float value)
        {
            var tag = Pic(Root.transform,"round",x,side*.5f-66,198,94,Cream);
            tag.name="View"+text;
            tag.raycastTarget=true;
            Text(tag.transform,text,0,0,180,84,40,Ink);
            var button=tag.gameObject.AddComponent<Button>();
            button.targetGraphic=tag;
            button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>
            {
                slider.value=Mathf.Approximately(slider.value,value) ? Split : value;
                Core.Audio.AudioManager.Instance?.Tap();
            });
            return tag;
        }

        static RawImage NewPhoto(Transform parent,string name,float side)
        {
            var image = new GameObject(name,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent,false);
            Place(image.transform,0,0,side,side);
            image.raycastTarget = false;
            return image;
        }

        void SetReveal(float fraction)
        {
            reveal.anchorMax=new Vector2(fraction,1);
            beforeTag.color=fraction>=.999f ? Honey : Cream;
            afterTag.color=fraction<=.001f ? Honey : Cream;
            // The handle remains fully inside the photograph at both extremes.
            float px=side*fraction;
            grip.anchoredPosition=new Vector2(Mathf.Clamp(px,55,side-55)-px,-side*.17f);
        }

        void SetTexture(RawImage image, Texture2D photo)
        {
            image.texture = photo;
            // Crop the centre of older 3:4 photos without stretching the room.
            float ratio = (float)photo.width / photo.height;
            float w = Mathf.Min(1,1/ratio), h = Mathf.Min(1,ratio);
            image.uvRect = new Rect((1-w)/2,(1-h)/2,w,h);
        }

        public void Show(Texture2D first, Texture2D last)
        {
            Root.SetActive(first && last);
            if (!first || !last) return;
            SetTexture(before,first);
            SetTexture(after,last);
            slider.SetValueWithoutNotify(Split);
            SetReveal(Split);
        }
    }
}
