using System.Collections.Generic;
using TMPro;
using TidyRoom.Gameplay;
using TidyRoom.Data;
using UnityEngine;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    public class ScrapbookUI : MonoBehaviour
    {
        [SerializeField] TMP_Text storiesListText;
        [SerializeField] List<LevelData> levels;
        readonly List<Texture2D> photos=new List<Texture2D>();
        GameObject page;
        int index;
        void OnEnable()
        {
            index=Mathf.Max(0,levels.FindLastIndex(l=>ProgressionManager.Instance.IsLevelCompleted(l.levelId)));
            RefreshScrapbook();
        }

        void OnDisable()
        {
            if(page) Destroy(page);
            foreach(var tex in photos) Destroy(tex);
            photos.Clear();
        }

        public void RefreshScrapbook()
        {
            OnDisable();
            var pm=ProgressionManager.Instance;
            var level=levels[index];
            bool done=pm.IsLevelCompleted(level.levelId);
            page=Pic(transform,"round",0,70,1000,1040,Cream).gameObject;
            var root=page.transform;
            Text(root,$"{index+1}    {level.levelTitle}",0,435,900,86,42,Ink);
            for(int i=0;i<2;i++)
            {
                float x=i==0?-238:238;
                Text(root,i==0?"BEFORE":"AFTER",x,343,400,66,30,Ink);
                var tex=done?RoomPhotos.Read(level.number,i==1):null;
                if(tex)
                {
                    photos.Add(tex);
                    var img=new GameObject("Photo",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                    img.transform.SetParent(root,false);
                    img.rectTransform.sizeDelta=new Vector2(440,587);
                    img.rectTransform.anchoredPosition=new Vector2(x,6);
                    img.texture=tex;
                }
                else Pic(root,"lock",x,0,130,130,Ink);
                var nav=Pic(root,"round",x,-740,270,100,Green);
                nav.raycastTarget=true;
                int step=i==0?-1:1;
                nav.gameObject.AddComponent<Button>().onClick.AddListener(()=>{
                    index=(index+levels.Count+step)%levels.Count;
                    RefreshScrapbook();
                });
                Text(nav.transform,i==0?"Previous":"Next",0,0,250,90,32,Color.white);
            }
            var hidden=level.items.Find(it=>it.isHiddenStoryItem);
            string message=hidden!=null && pm.Data.foundStoryIds.Contains(hidden.itemId)
                ? hidden.storySnippet : done?"Find the hidden keepsake to reveal its story.":"Finish this room to unlock its photos.";
            Text(root,message,0,-398,910,170,30,Ink);
            storiesListText.gameObject.SetActive(false);
        }
    }
}
