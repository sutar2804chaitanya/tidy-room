using System.Collections.Generic;
using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    /// <summary>
    /// Lets the player pick from Levels 1-24 (with lock states & star counts)
    /// and optional Timed Mode, passing the chosen LevelData into LevelSessionContext.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class LevelSelectUI : MonoBehaviour
    {
        [SerializeField] private List<LevelData> levels = new List<LevelData>();
        [SerializeField] private List<Button> levelButtons = new List<Button>();
        [SerializeField] private string gameplaySceneName = "01_Gameplay";
        [SerializeField] private bool timedMode;

        private void OnEnable()
        {
            RefreshLevelMap();
        }

        public LevelData Current => levels[GetCurrentUnlockedIndex()];
        public List<LevelData> Rooms => levels;
        RectTransform pulse;
        GameObject introPanel;
        Material lockedPhoto;
        bool styled;

        void OnDestroy()
        {
            if (lockedPhoto) Destroy(lockedPhoto);
        }
        static string lastWin;
        public static void RememberWin(string id) => lastWin=id;

        void Update()
        {
            if(pulse) pulse.localScale=Vector3.one*(1+.065f*Mathf.Sin(Time.unscaledTime*4));
        }

        public void RefreshLevelMap()
        {
            if (levelButtons.Count==0 || styled) return;
            styled=true;
            Wallpaper(transform);
            lockedPhoto = new Material(Resources.Load<Shader>("Tidy/LockedPhoto"));
            var title=transform.Find("LevelSelectTitle").GetComponent<TMP_Text>();
            title.text="Room journal";
            FitLabel(title,-30,809,762,155,86);
            var gear=Existing(transform,"RoomSettings","",406,812,151,145,Cream);
            Badge(gear.transform,Sticker.Settings,0,4,123);
            var timedToggle=transform.Find("TimedModeToggle").GetComponent<Toggle>();
            Place(timedToggle.transform,0,643,504,110);
            foreach(Transform child in timedToggle.transform) child.gameObject.SetActive(false);
            timedToggle.transition=Selectable.Transition.None;
            timedToggle.graphic=null;
            timedToggle.targetGraphic=Surface(timedToggle.transform,Cream,true);
            Text(timedToggle.transform,"Timed mode",-90,0,304,89,42,Ink);
            SwitchTrack(timedToggle,139);
            Existing(transform,"LevelBackBtn","Back",0,-810,480,138,Green,54);
            int current=GetCurrentUnlockedIndex();
            var content=(RectTransform)levelButtons[0].transform.parent;
            var scroll=content.GetComponentInParent<ScrollRect>();
            content.GetComponent<GridLayoutGroup>().enabled=false;
            content.GetComponent<ContentSizeFitter>().enabled=false;
            content.sizeDelta=new Vector2(980,6*1210);
            foreach(Transform child in content)
                if(!child.GetComponent<Button>()) Destroy(child.gameObject);
            pulse=null;
            for(int i=0;i<levels.Count;i++)
            {
                var data=levels[i];
                int stars=GetBestStarsForLevel(i);
                bool open=IsLevelUnlocked(i), now=i==current && stars==0;
                float top=3630-i/4*1210;
                if(i%4==0)
                    Text(content,$"{i/4+1}    {data.chapterName.ToUpperInvariant()}",0,top-55,920,87,50,Ink);
                var btn=levelButtons[i];
                btn.interactable=open;
                var rect=(RectTransform)btn.transform;
                for(int k=rect.childCount-1;k>=0;k--)
                {
                    var child=rect.GetChild(k).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
                rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
                rect.anchoredPosition=new Vector2(0,top-235-i%4*276);
                rect.sizeDelta=new Vector2(936,252);
                var bg=btn.GetComponent<Image>();
                bg.sprite=Icon("round");
                if (!btn.TryGetComponent<Core.UI.UIButtonBounce>(out _)) btn.gameObject.AddComponent<Core.UI.UIButtonBounce>();
                bg.type=Image.Type.Sliced;
                bg.color=new Color32(32,83,78,255);
                btn.transition=Selectable.Transition.None;
                Pic(rect,"round",0,3,920,232,now?new Color32(181,236,206,255):Cream);
                var window=Pic(rect,"round",-190,now?22:3,332,now?162:200,Color.white);
                window.name="Picture";
                window.gameObject.AddComponent<RectMask2D>();
                if(data.backgroundClean)
                {
                    var photo=Pic(window.transform,"photo",0,0,332,498,Color.white);
                    photo.sprite=data.backgroundClean;
                    if (!open) photo.material=lockedPhoto;
                    photo.preserveAspect=false;
                }
                Pic(rect,"round",-407,3,79,191,now?Honey:new Color32(32,83,78,255));
                Text(rect,(i+1).ToString("00"),-407,4,76,70,39,now?Ink:Color.white);
                Text(rect,data.levelTitle,146,57,341,79,43,Ink);
                Text(rect,data.difficultyLabel,146,-8,318,56,32,Ink);
                for(int j=0;j<3;j++) Pic(rect,"star",86+60*j,-67,54,54,j<stars?Color.white:new Color(.65f,.65f,.65f,.32f));
                var badge=Pic(rect,"dot",382,3,111,111,open?Green:Ink);
                Pic(badge.transform,now?"play":open?"check":"lock",0,0,78,78,Color.white);
                if(stars==3) Pic(rect,"crown",382,76,86,78,Gold);
                if(now)
                {
                    pulse=badge.rectTransform;
                    var track=Pic(rect,"round",-190,-83,330,20,Ink);
                    track.name="CardProgress";
                    track.pixelsPerUnitMultiplier=3.5f;
                    float w=320*Mathf.Clamp01(ProgressionManager.Instance.BestFraction(data.levelId));
                    if(w>0)
                    {
                        var fill=Pic(rect,"round",-350+w*.5f,-83,w,12,Green);
                        fill.name="CardProgressFill";
                        fill.pixelsPerUnitMultiplier=6;
                    }
                    if(lastWin!=null) StartCoroutine(Reveal(rect));
                }
            }
            lastWin=null;
            scroll.StopMovement();
            content.anchoredPosition=new Vector2(0,Mathf.Min(7260-(scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform).rect.height,current/4*1210));
        }

        System.Collections.IEnumerator Reveal(RectTransform card)
        {
            for(float t=0;t<1;t+=Mathf.Min(Time.unscaledDeltaTime,.05f)*1.8f)
            {
                card.localScale=Vector3.one*(1-.38f*Mathf.Pow(1-t,2)*Mathf.Cos(t*8));
                yield return null;
            }
            card.localScale=Vector3.one;
        }

        private int GetCurrentUnlockedIndex()
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (IsLevelUnlocked(i) && GetBestStarsForLevel(i) == 0)
                {
                    return i;
                }
            }
            return 0;
        }

        public void SetTimedMode(bool enabled)
        {
            timedMode = enabled;
        }

        public bool IsLevelUnlocked(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return false;
            if (index == 0) return true;
            if (ProgressionManager.Instance == null) return index == 0;

            string previousId = levels[index - 1].levelId;
            return ProgressionManager.Instance.IsLevelCompleted(previousId);
        }

        public void SelectLevelByIndex(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return;
            if (!IsLevelUnlocked(index)) return;

            if (introPanel) return;
            var data=levels[index];
            var intro=Pic(transform,"round",0,0,2800,3200,new Color(.17f,.08f,.22f,.68f));
            intro.name="Intro";
            introPanel=intro.gameObject;
            intro.raycastTarget=true;
            var root=Modal(intro.gameObject,913,1350);
            Text(root,data.levelTitle,0,541,778,125,68,Ink);
            var inset=Pic(root,"round",0,218,780,445,Color.white);
            inset.gameObject.AddComponent<RectMask2D>();
            var picture=Pic(inset.transform,"picture",0,0,780,1170,Color.white);
            picture.sprite=data.backgroundClean;
            Text(root,data.chapterStory,0,-122,814,213,42,Ink);
            Text(root,$"{data.mechanicTag}   /   {data.items.FindAll(i=>!i.isHiddenStoryItem).Count} items",0,-255,773,88,41,Ink);
            ActionButton(root,"StartRoom","START",0,-391,665,146,Green,()=>{
                LevelSessionContext.SetLevel(data,timedMode,false);
                SceneManager.LoadScene(gameplaySceneName);
            },58);
            ActionButton(root,"BackToRooms","Back",0,-547,413,119,Honey,()=>CloseIntro(),45);
        }

        public bool CloseIntro()
        {
            if (!introPanel || !introPanel.activeInHierarchy) return false;
            introPanel.SetActive(false);
            Destroy(introPanel);
            introPanel=null;
            return true;
        }

        public int GetBestStarsForLevel(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return 0;
            if (ProgressionManager.Instance == null) return 0;

            string id = levels[index].levelId;
            LevelProgressEntry entry = ProgressionManager.Instance.Data.levelProgress.Find(p => p.levelId == id);
            return entry != null ? entry.bestStars : 0;
        }
    }
}
