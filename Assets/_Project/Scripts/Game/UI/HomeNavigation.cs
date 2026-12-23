using System.Linq;
using TMPro;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.UI;
using static TidyRoom.UI.RoomArt;

namespace TidyRoom.UI
{
    public partial class MainMenuUI
    {
        readonly Image[] streakDots=new Image[7];
        readonly Image[] tabs=new Image[5];
        readonly Image[] avatars=new Image[4];
        Transform navigation;
        GameObject profile;
        Image profileIcon;
        TMP_Text profileName, profileBalance;

        void BuildNavigation()
        {
            navigation=transform.Find("BottomNavBar");
            Surface(navigation,Cream);
            Place(navigation,0,151,1044,236,0);
            BuildProfile();
            transform.Find("PlayButton").SetParent(navigation,false);
            bool online=Endpoint()!=null;
            Image Tab(int i,string id,string title,Sprite icon,UnityEngine.Events.UnityAction show)
            {
                int slot=i==4 && !online?3:i;
                float x=online?(i-2)*202:(slot-1.5f)*252;
                var button=id=="PlayButton"
                    ?Existing(navigation,id,title,x,0,198,200,Blush)
                    :ActionButton(navigation,id,title,x,0,198,200,Blush,show);
                if(id=="PlayButton") button.onClick.AddListener(GoHome);
                tabs[i]=button.transform.Find("ButtonFace").GetComponent<Image>();
                FitLabel(button.GetComponentInChildren<TMP_Text>(),0,-53,180,65,36);
                return Art(button.transform,icon,0,36,113,111);
            }
            Tab(0,"HomeTab","Home",RoomSprites.Get(Sticker.Home),GoHome);
            Tab(1,"PlayButton","Play",Icon("play"),GoHome).color=Green;
            Tab(2,"FriendsTab","Friends",RoomSprites.Get(Sticker.Toys),()=>{ if(online) OpenBoard(false); else OpenFriends(); });
            if(online) Tab(3,"RanksButton","Leaderboard",RoomSprites.Get(Sticker.Trophy),()=>OpenBoard(true));
            profileIcon=Tab(4,"ProfileTab","Profile",RoomSprites.Get(Pose.Sit),OpenProfile);
            UpdateAvatar();
            GoHome();
        }

        void SelectTab(int active)
        {
            if(profile) profile.SetActive(active==4);
            if(boardPanel) boardPanel.SetActive(active==2 || active==3);
            navigation.SetAsLastSibling();
            for(int i=0;i<tabs.Length;i++)
                if(tabs[i]) tabs[i].color=i==active?Mint:i==1?Honey:Cream;
        }

        void GoHome()
        {
            SelectTab(0);
            RefreshUI();
        }

        Transform MakeTabPage(string id,out GameObject panel)
        {
            panel=Pic(transform,"round",0,0,1080,1920,Cream).gameObject;
            panel.name=id;
            Wallpaper(panel.transform);
            var card=Card(panel.transform,0,130,962,1490,Cream,10);
            Tape(card,-322,730,13);
            Tape(card,322,730,-13);
            return card;
        }

        void BuildProfile()
        {
            var page=MakeTabPage("PlayerProfile",out profile);
            var pm=ProgressionManager.Instance;
            var d=pm.Data;
            Text(page,"PROFILE",0,627,800,116,80,Ink);
            profileName=Text(page,"",0,515,810,88,51,Green);
            Text(page,"Choose your avatar",0,402,790,77,42,Ink);
            for(int i=0;i<avatars.Length;i++)
            {
                int index=i;
                var b=ActionButton(page,"Avatar"+i,"",(i-1.5f)*210,255,190,190,Blush,()=>{
                    pm.Data.avatarIndex=index;
                    pm.SaveProgress();
                    UpdateAvatar();
                });
                avatars[i]=b.transform.Find("ButtonFace").GetComponent<Image>();
                Art(b.transform,RoomSprites.Get((Pose)i),0,4,151,150);
            }
            int count=rooms.Rooms.Count(r=>pm.IsLevelCompleted(r.levelId));
            var stats=Pic(page,"round",0,-22,835,273,Blush).transform;
            Text(stats,$"{count}/{rooms.Rooms.Count} rooms     {d.levelProgress.Sum(r=>r.bestStars)} stars",0,73,780,82,46,Ink);
            Badge(stats,Sticker.Star,-353,76,72);
            Badge(stats,Sticker.Coin,-353,-9,72);
            profileBalance=Text(stats,"",0,-45,810,140,40,Ink);
            void Shortcut(string id,string title,Sticker icon,int x,int y)
            {
                navigation.Find(id).SetParent(page,false);
                var b=Existing(page,id,title,x,y,405,165,Honey,44);
                Badge(b.transform,icon,-123,5,116);
                Place(b.GetComponentInChildren<TMP_Text>().transform,53,4,253,112);
                b.onClick.AddListener(GoHome);
            }
            Shortcut("NavShopBtn","Shop",Sticker.Shop,-213,-297);
            Shortcut("NavScrapbookBtn","Album",Sticker.Album,213,-297);
            Shortcut("NavSettingsBtn","Settings",Sticker.Settings,213,-503);
            ActionButton(page,"FriendsButton",$"Notes  {count}/{rooms.Rooms.Count}",-213,-503,405,165,Mint,
                ()=>{ GoHome(); OpenFriends(); },43);
            Text(page,"Tap the streak on Home for missions",0,-649,852,82,38,Ink);
        }

        void OpenProfile()
        {
            SelectTab(4);
            var d=ProgressionManager.Instance.Data;
            profileName.text=rankings?.name ?? "My Keepsill";
            profileBalance.text=$"{d.coins} coins     {d.foundStoryIds.Count} keepsakes\nStreak   {Days(d.dailyStreak)}     Best   {Days(d.bestStreak)}";
        }

        void UpdateAvatar()
        {
            int choice=Mathf.Clamp(ProgressionManager.Instance.Data.avatarIndex,0,avatars.Length-1);
            for(int i=0;i<avatars.Length;i++) avatars[i].color=i==choice?Mint:Blush;
            profileIcon.sprite=RoomSprites.Get((Pose)choice);
        }
    }
}
