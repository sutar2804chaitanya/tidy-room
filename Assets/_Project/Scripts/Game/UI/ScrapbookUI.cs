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
        int index;
        Texture2D before, after;
        PhotoWipe photos;
        TMP_Text roomName;
        Transform page;
        Image memoryIcon, locked, thumbnail;
        TMP_Text lockedCaption;

        void OnEnable()
        {
            if (!page) StyleAlbum();
            index=Mathf.Max(0,levels.FindLastIndex(l=>ProgressionManager.Instance.IsLevelCompleted(l.levelId)));
            RefreshScrapbook();
        }

        void OnDisable() => ReleasePhotos();

        void ReleasePhotos()
        {
            if (before) Destroy(before);
            if (after) Destroy(after);
            before=after=null;
        }

        void StyleAlbum()
        {
            Wallpaper(transform);
            Heading(transform.Find("ScrapTitle").GetComponent<TMP_Text>(),Sticker.Album,"ROOM ALBUM",829);
            page=Card(transform,0,91,960,1298,Cream,10);
            Tape(page,291,645,-11);
            Tape(page,-291,645,11);
            roomName=Text(page,"",0,550,868,113,58,Ink);
            photos=new PhotoWipe(page,"Photo",51,838);
            var box=Pic(page,"round",0,51,840,840,Blush);
            box.gameObject.AddComponent<RectMask2D>();
            thumbnail=Art(box.transform,null,0,0,839,1680);
            thumbnail.color=new Color(1,1,1,.45f);
            var chip=Pic(box.transform,"round",0,0,762,280,Cream);
            locked=Pic(chip.transform,"lock",0,61,116,116,Ink);
            lockedCaption=Text(chip.transform,"",0,-55,698,132,41,Ink);
            memoryIcon=Art(page,null,-344,-497,140,140);
            memoryIcon.name="MemoryIcon";
            storiesListText.name="MemoryStory";
            storiesListText.transform.SetParent(page,false);
            FitLabel(storiesListText,77,-493,648,181,39,true);
            storiesListText.alignment=TextAlignmentOptions.MidlineLeft;
            ActionButton(transform,"PrevPhoto","Previous",-262,-680,453,141,Lilac,()=>Step(-1),48);
            ActionButton(transform,"NextPhoto","Next",262,-680,453,141,Honey,()=>Step(1),48);
            Existing(transform,"ScrapBackBtn","Back",0,-852,548,133,Green,51);
        }

        void Step(int delta)
        {
            index=(index+levels.Count+delta)%levels.Count;
            RefreshScrapbook();
        }

        public void RefreshScrapbook()
        {
            ReleasePhotos();
            var pm=ProgressionManager.Instance;
            var level=levels[index];
            var memory=level.items.Find(it=>it.isHiddenStoryItem);
            bool done=pm.IsLevelCompleted(level.levelId);
            bool found=memory!=null && pm.Data.foundStoryIds.Contains(memory.itemId);
            roomName.text=$"{index+1}   {level.levelTitle}";
            if (done)
            {
                before=RoomPhotos.Read(level.number,false);
                after=RoomPhotos.Read(level.number,true);
            }
            photos.Show(before,after);
            thumbnail.transform.parent.gameObject.SetActive(!before || !after);
            thumbnail.sprite=level.backgroundClean;
            locked.sprite=done?RoomSprites.Get(Sticker.Album):Icon("lock");
            locked.color=done?Color.white:Ink;
            lockedCaption.text=done?"Replay this room to take new photos.":"Finish this room to unlock its photos.";
            memoryIcon.sprite=found?memory.sprite:RoomSprites.Get(Sticker.Clue);
            storiesListText.text=found?memory.storySnippet:
                done?"Slide the photo to compare. Find the hidden keepsake to unlock its story.":level.chapterStory;
        }
    }
}
