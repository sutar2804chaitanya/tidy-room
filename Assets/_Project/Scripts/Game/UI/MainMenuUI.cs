using System.Linq;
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
    /// Connects the Main Menu buttons (Play, Daily Challenge, Pet/Audio/Haptic Toggles, Coins & Stars).
    /// </summary>
    public partial class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string gameplaySceneName = "01_Gameplay";

        [Header("Optional References")]
        [SerializeField] private DailyChallengeManager dailyChallengeManager;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text streakText;
        [SerializeField] private TMP_Text dailyStatusText;
        [SerializeField] private Toggle petToggle;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle hapticToggle;
        [SerializeField] private Toggle hintsToggle;
        [SerializeField] private Toggle notificationsToggle;

        [SerializeField] private LevelSelectUI rooms;
        [SerializeField] private Texture2D teddy;
        GameObject missions, resetPrompt;
        private void Start()
        {
            StyleHome();
            RefreshUI();
            if(LevelSessionContext.SelectedLevel!=null && !LevelSessionContext.IsDailyChallenge)
                rooms.gameObject.SetActive(true);
            LevelSessionContext.SetLevel(null);

            if (ProgressionManager.Instance != null)
            {
                if (petToggle != null)
                {
                    petToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.petEnabled);
                    petToggle.onValueChanged.AddListener(OnPetToggleChanged);
                }

                if (soundToggle != null)
                {
                    soundToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.soundEnabled);
                    soundToggle.onValueChanged.AddListener(OnSoundToggleChanged);
                }

                if (musicToggle != null)
                {
                    musicToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.musicEnabled);
                    musicToggle.onValueChanged.AddListener(OnMusicToggleChanged);
                }

                if (hapticToggle != null)
                {
                    hapticToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.hapticEnabled);
                    hapticToggle.onValueChanged.AddListener(v => ProgressionManager.Instance?.SetHapticEnabled(v));
                }

                if (hintsToggle != null)
                {
                    hintsToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.hintsEnabled);
                    hintsToggle.onValueChanged.AddListener(v => ProgressionManager.Instance?.SetHintsEnabled(v));
                }

                if (notificationsToggle != null)
                {
                    notificationsToggle.SetIsOnWithoutNotify(ProgressionManager.Instance.Data.notificationsEnabled);
                    notificationsToggle.onValueChanged.AddListener(v => ProgressionManager.Instance?.SetNotificationsEnabled(v));
                }
                StyleSettings();
            }
        }

        void StyleHome()
        {
            var pm=ProgressionManager.Instance;
            var level=rooms.Current;
            var top=transform.Find("TopBar");
            Place(top,0,-108,1014,139,1);
            Surface(top,Cream);
            var streak=transform.Find("BottomNavBar/NavHomeBtn");
            streak.SetParent(top,false);
            var rewards=Existing(top,"NavHomeBtn","",-314,0,365,125,Honey);
            rewards.onClick.AddListener(OpenMissions);
            Badge(streak,Sticker.Gift,-122,3,91);
            streakText.transform.SetParent(streak,false);
            FitLabel(streakText,38,21,238,69,36);
            for(int i=0;i<7;i++) streakDots[i]=Pic(streak,"dot",-47+28*i,-23,20,20,Cream);
            readyBadge=Pic(streak,"dot",-143,38,56,56,Green).gameObject;
            Text(readyBadge.transform,"!",0,0,50,52,39,Color.white);
            Badge(top,Sticker.Star,-69,0,99);
            FitLabel(starsText,68,0,180,100,40);
            Badge(top,Sticker.Coin,247,0,104);
            FitLabel(coinsText,379,0,179,100,40);

            var logo=transform.Find("TitleCard");
            Place(logo,0,583,787,246);
            Surface(logo,Cream);
            var heading=logo.Find("Title").GetComponent<TMP_Text>();
            heading.text="TIDY ROOM";
            FitLabel(heading,0,34,711,155,111);
            Text(logo,$"{level.chapterName}    /    Room {level.number}",0,-66,695,86,44,Ink);
            Tape(logo,-298,107,16);
            Tape(logo,298,107,-16);

            var frame=Card(transform,0,94,818,631,Cream,10);
            var inset=Pic(frame,"round",0,65,734,414,Color.white);
            inset.gameObject.AddComponent<RectMask2D>();
            var preview=Pic(inset.transform,"photo",0,0,734,1101,Color.white);
            preview.sprite=level.backgroundClean;
            int done=Mathf.RoundToInt(pm.BestFraction(level.levelId)*100);
            Text(frame,level.levelTitle,-13,-195,502,91,56,Ink);
            var bar=Pic(frame,"round",-55,-258,395,23,Blush);
            if(done>0) Pic(bar.transform,"round",-196+1.96f*done,0,3.92f*done,22,Green);
            Text(frame,$"Best {done}%",245,-255,190,66,35,Ink);
            var bear=new GameObject("Teddy",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            bear.transform.SetParent(frame,false);
            Place(bear.transform,-354,-115,266,266);
            bear.texture=teddy;
            bear.uvRect=new Rect(.5f,.5f,.5f,.5f);
            bear.raycastTarget=false;
            var play=ActionButton(transform,"ContinueRoom",pm.IsLevelCompleted(level.levelId)?"Replay room":"Play room",0,-335,715,165,Green,()=>{
                rooms.gameObject.SetActive(true);
                rooms.SelectLevelByIndex(rooms.Rooms.IndexOf(level));
            },66);
            Pic(play.transform,"play",-235,5,116,112,Cream).name="HomePlayIcon";
            transform.Find("DailyReward").gameObject.SetActive(false);
            var daily=Existing(transform,"DailyButton","Daily Tidy",0,-530,715,145,Honey,53);
            Badge(daily.transform,Sticker.Gift,-274,6,131);
            Place(daily.GetComponentInChildren<TMP_Text>().transform,-66,5,300,105);
            dailyStatusText.transform.SetParent(daily.transform,false);
            FitLabel(dailyStatusText,210,6,243,100,39);

            BuildNavigation();
            transform.parent.Find("DecorShopPanel/ShopBackBtn").GetComponent<Button>().onClick.AddListener(RefreshUI);
        }

        // One note per campaign room. Existing saves use the same completion records.
        static readonly string[] Notes={
            "I made it just as the lights went down. I sang the first song twice on the walk home!",
            "I had room to flip the last crepe. Even the camera crew wanted a taste.",
            "The tub is sparkling. Pip watched from a very safe distance.",
            "We projected the concert on the wall. I saved you the best seat.",
            "Our fort fits six cousins and a cat. The password is pancakes.",
            "I found a tiny sock inside a pillowcase. Now everyone has a pair again.",
            "I made one more pancake in the shape of a paw. Guess who wanted it?",
            "Every toy made it home. The little red truck got a medal.",
            "I wrote our first line. It starts with a knock at the door.",
            "I painted a yellow door on the cover. Can you spot the paw print?",
            "I found our title between two old maps. The Long Way Home.",
            "The last page folds out into a map. Follow the little red stitches.",
            "I left a mint on every pillow. This place finally feels like ours.",
            "The first daisy opened this morning. I pressed it for your book.",
            "I read three chapters in the sun. Pip slept through all three.",
            "Our guests unpacked before tea. They asked if they could stay another night.",
            "The pastry case emptied in ten minutes! I saved you a cinnamon roll.",
            "The dogs shared their biscuits. Pip kept the box.",
            "We danced barefoot on the porch until the tide came in.",
            "The children drew their own endings. Every single one had a cat.",
            "The letter fits the pocket in our book. It has the address we needed.",
            "Under all that dust I found the blue tiles I remember from childhood.",
            "We squeezed onto the old sofa for a photo. You belong in it too.",
            "I kept this room for you. Now every time I pass the door, I smile."
        };

        GameObject friends, readyBadge;
        TMP_Text visitBonus;
        System.DateTime shownDate;
        float nextDateCheck;

        void OpenFriends()
        {
            var people=rooms.Rooms.GroupBy(r=>r.characterName).ToArray();
            var latest=rooms.Rooms.LastOrDefault(r=>ProgressionManager.Instance.IsLevelCompleted(r.levelId));
            int index=latest ? System.Array.FindIndex(people,p=>p.Key==latest.characterName) : 0;
            var bg=Pic(transform.parent,"round",0,0,1080,1920,Color.white);
            friends=bg.gameObject;
            friends.name="FriendsPanel";
            var page=Modal(friends,962,1630);
            Text(page,"STORY NOTES",0,698,755,125,78,Ink);
            var nameLabel=Text(page,"",0,555,590,104,68,Ink);
            var rank=Text(page,"",0,461,810,83,42,Green);
            var cards=new Transform[3];
            var titles=new TMP_Text[3];
            var messages=new TMP_Text[3];
            var stamps=new Image[3];
            for(int i=0;i<3;i++)
            {
                var card=Pic(page,"round",0,226-343*i,858,308,Mint);
                cards[i]=card.transform;
                stamps[i]=Badge(card.transform,Sticker.Star,-345,75,106);
                titles[i]=Text(card.transform,"",42,89,630,86,46,Ink);
                messages[i]=Text(card.transform,"",0,-44,760,175,40,Ink);
                Style(messages[i],40,Ink,true);
            }
            void Show(int delta)
            {
                index=(index+delta+people.Length)%people.Length;
                var person=people[index];
                int count=0, i=0;
                foreach(var room in person.OrderBy(r=>r.number))
                {
                    bool earned=ProgressionManager.Instance.IsLevelCompleted(room.levelId);
                    if(earned) count++;
                    cards[i].GetComponent<Image>().color=earned?Mint:Blush;
                    stamps[i].sprite=earned?RoomSprites.Get(Sticker.Star):Icon("lock");
                    stamps[i].color=earned?Color.white:Ink;
                    titles[i].text=$"{room.number}   {room.levelTitle}";
                    messages[i].text=earned?Notes[room.number-1]:$"Finish room {room.number} to read this note.";
                    i++;
                }
                nameLabel.text=person.Key;
                string bond=count==3?"Best friends":count==2?"Close friends":count==1?"Friends":"New faces";
                rank.text=$"{bond}    {count}/3 notes";
            }
            ActionButton(page,"PrevFriend","Prev",-346,547,162,108,Honey,()=>Show(-1),37);
            ActionButton(page,"NextFriend","Next",346,547,162,108,Honey,()=>Show(1),37);
            ActionButton(page,"FriendsBack","Back",0,-708,463,133,Green,CloseFriends,51);
            Show(0);
        }

        void CloseFriends()
        {
            friends.SetActive(false);
            Destroy(friends);
        }

        void StyleSettings()
        {
            var panel=musicToggle.transform.parent;
            Wallpaper(panel);
            Heading(panel.Find("SettingsTitle").GetComponent<TMP_Text>(),Sticker.Settings,"SETTINGS",792);
            var sheet=Card(panel,0,22,926,1260,Cream,10);
            // Place the card and its shadow behind the live switches.
            sheet.parent.SetSiblingIndex(2);
            panel.GetChild(panel.childCount-1).SetSiblingIndex(1);
            Tape(sheet,-292,618,12);
            Tape(sheet,292,618,-12);
            Switch(musicToggle,"Music",RoomSprites.Get(Sticker.Music),492);
            Switch(soundToggle,"Sound effects",RoomSprites.Get(Sticker.Sound),305);
            Switch(hapticToggle,"Vibration",RoomSprites.Get(Sticker.Vibration),118);
            Switch(hintsToggle,"Guided hints",RoomSprites.Get(Sticker.Clue),-69);
            Switch(petToggle,"Pet visits",RoomSprites.Get(Pose.Sit),-256);
            Switch(notificationsToggle,"Notifications",RoomSprites.Get(Sticker.Gift),-443);
            ActionButton(panel,"AskReset","Reset progress",-220,-777,475,135,Blush,ShowResetPrompt,45);
            Existing(panel,"SettingsBackBtn","Back",260,-777,406,135,Green,55);
        }

        private void ShowResetPrompt()
        {
            if (!resetPrompt)
            {
                var shade=Pic(musicToggle.transform.parent,"round",0,0,0,0,Ink);
                resetPrompt=shade.gameObject;
                resetPrompt.name="ConfirmReset";
                var paper=Modal(resetPrompt,940,1130);
                Art(paper,RoomSprites.Get(Pose.Crouch),0,383,342,229);
                Text(paper,"Start over?",0,200,820,121,77,Ink);
                Text(paper,"This clears your rooms, stars, coins, decor and album on this device. You cannot undo it.",
                    0,-5,758,271,48,Ink);
                ActionButton(paper,"KeepProgress","Keep playing",0,-242,704,147,Green,
                    ()=>resetPrompt.SetActive(false),57);
                ActionButton(paper,"ConfirmStartOver","Reset progress",0,-409,610,121,Coral,OnResetProgressConfirmed,46);
            }
            resetPrompt.SetActive(true);
        }

        public void RefreshUI()
        {
            if (ProgressionManager.Instance == null) return;
            shownDate=System.DateTime.Today;
            ProgressionManager.Instance.RefreshCalendar();
            if(readyBadge) readyBadge.SetActive(ProgressionManager.Instance.MissionReady);

            if (coinsText != null)
            {
                coinsText.text = $"{ProgressionManager.Instance.Data.coins}";
            }

            if (starsText != null)
            {
                int totalStars = 0;
                foreach (var entry in ProgressionManager.Instance.Data.levelProgress)
                {
                    totalStars += entry.bestStars;
                }
                starsText.text = $"{totalStars} Stars";
            }

            if (livesText != null)
            {
                livesText.text = $"{ProgressionManager.Instance.Data.lives} Full";
            }

            if (streakText != null)
            {
                int s = ProgressionManager.Instance.Data.dailyStreak;
                streakText.text = $"Day {Mathf.Max(1, s)} Streak";
                for(int i=0;i<7;i++)
                    if(streakDots[i]) streakDots[i].color=i<=(Mathf.Max(1,s)-1)%7?Green:Cream;
            }

            if (dailyStatusText != null)
            {
                DailyChallengeManager mgr = dailyChallengeManager != null ? dailyChallengeManager : DailyChallengeManager.Instance;
                if (mgr != null)
                {
                    bool doneToday = ProgressionManager.Instance.IsDailyCompleted(mgr.GetTodaysChallengeKey());
                    dailyStatusText.text = doneToday ? "Done for today" : $"+{mgr.BonusCoinReward} coins";
                }
            }
        }

        readonly Button[] claim=new Button[2];
        readonly TMP_Text[] goals=new TMP_Text[2];
        readonly RectTransform[] meters=new RectTransform[2];

        void OpenMissions()
        {
            var pm=ProgressionManager.Instance;
            pm.RefreshCalendar();
            if(!missions)
            {
                var bg=Pic(transform.parent,"round",0,0,1080,1920,Color.white);
                missions=bg.gameObject;
                missions.name="MissionsPanel";
                Wallpaper(bg.transform);
                Badge(bg.transform,Sticker.Missions,-398,790,173);
                Text(bg.transform,"MISSIONS",50,789,700,151,90,Ink);
                visitBonus=Text(bg.transform,"",0,646,966,94,42,Ink);
                Text(bg.transform,"Weekly goals reset Monday",0,-643,826,73,38,Ink);
                for(int i=0;i<2;i++)
                {
                    int n=i;
                    var row=Card(bg.transform,0,283-596*i,924,524,Cream,10);
                    Tape(row,278,253,-10);
                    Badge(row,i==0?Sticker.Home:Sticker.Clean,-302,98,201);
                    Text(row,i==0?"Finish 5 rooms":"Clean 20 objects",83,168,595,98,56,Ink);
                    var track=Pic(row,"round",32,46,438,44,Blush);
                    meters[i]=Pic(track.transform,"round",0,0,0,44,Green).rectTransform;
                    goals[i]=Text(row,"",332,48,151,77,37,Ink);
                    Badge(row,Sticker.Coin,-316,-136,121);
                    Text(row,i==0?"+100":"+75",-177,-138,182,105,53,Ink);
                    claim[i]=ActionButton(row,i==0?"ClaimRooms":"ClaimItems","",155,-139,443,136,Green,()=>{
                        bool granted=n==0 ? pm.ClaimWeeklyRoomsMission() : pm.ClaimWeeklyItemsMission();
                        if(granted) Core.Audio.AudioManager.Instance?.AwardCoins();
                        RefreshUI();
                        RefreshMissions();
                    },45);
                }
                ActionButton(bg.transform,"MissionsBack","Back",0,-783,520,151,Green,()=>missions.SetActive(false),53);
            }
            missions.SetActive(true);
            RefreshMissions();
        }

        void RefreshMissions()
        {
            var d=ProgressionManager.Instance.Data;
            visitBonus.text=$"Day {d.dailyStreak}   Best {d.bestStreak}    +{ProgressionManager.LoginBonus(d.dailyStreak)} today    +{ProgressionManager.LoginBonus(d.dailyStreak+1)} tomorrow";
            for(int i=0;i<2;i++)
            {
                int goal=i==0?5:20;
                int amount=Mathf.Min(goal,i==0?d.weeklyRoomsCompleted:d.weeklyItemsCleaned);
                bool taken=i==0?d.weeklyRoomsMissionClaimed:d.weeklyItemsMissionClaimed;
                goals[i].text=$"{amount}/{goal}";
                float w=438f*amount/goal;
                meters[i].sizeDelta=new Vector2(w,44);
                meters[i].anchoredPosition=new Vector2((w-438)/2,0);
                bool ready=!taken && amount>=goal;
                claim[i].interactable=ready;
                claim[i].transform.Find("ButtonFace").GetComponent<Image>().color=ready?Green:taken?Mint:Blush;
                var label=claim[i].GetComponentInChildren<TMP_Text>();
                label.text=ready?"Claim":taken?"Claimed":"In progress";
                label.color=ready?Color.white:Ink;
            }
        }

        void Update()
        {
            if(Time.unscaledTime>=nextDateCheck)
            {
                nextDateCheck=Time.unscaledTime+1;
                if(shownDate!=System.DateTime.Today)
                {
                    RefreshUI();
                    if(missions && missions.activeSelf) RefreshMissions();
                }
            }
            if(!Input.GetKeyDown(KeyCode.Escape)) return;
            if(friends && friends.activeSelf) { CloseFriends(); return; }
            if(resetPrompt && resetPrompt.activeInHierarchy) { resetPrompt.SetActive(false); return; }
            if (rooms && rooms.CloseIntro()) return;
            for(int i=transform.parent.childCount-1;i>=0;i--)
            {
                var other=transform.parent.GetChild(i);
                if(other!=transform && other.gameObject.activeSelf)
                {
                    other.gameObject.SetActive(false);
                    RefreshUI();
                    return;
                }
            }
            GoHome();
        }

        public void OnPlayPressed()
        {
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void OnDailyChallengePressed()
        {
            DailyChallengeManager mgr = dailyChallengeManager != null ? dailyChallengeManager : DailyChallengeManager.Instance;
            if (mgr != null && ProgressionManager.Instance != null && ProgressionManager.Instance.IsDailyCompleted(mgr.GetTodaysChallengeKey()))
            {
                if (dailyStatusText != null) dailyStatusText.text = "Done for today";
                return;
            }

            if (mgr != null)
            {
                LevelData dailyLevel = mgr.GetTodaysChallenge();
                if (dailyLevel != null)
                {
                    LevelSessionContext.SetLevel(dailyLevel, timedMode: false, isDaily: true);
                }
            }
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void OnResetProgressConfirmed()
        {
            if (!resetPrompt || !resetPrompt.activeInHierarchy || !ProgressionManager.Instance) return;
            ProgressionManager.Instance.ResetProgress();
            RoomPhotos.Clear(rooms.Rooms.Count);
            LevelSessionContext.SetLevel(null);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnPetToggleChanged(bool isOn)
        {
            ProgressionManager.Instance?.SetPetEnabled(isOn);
        }

        private void OnSoundToggleChanged(bool isOn)
        {
            ProgressionManager.Instance?.SetSoundEnabled(isOn);
        }

        private void OnMusicToggleChanged(bool isOn)
        {
            ProgressionManager.Instance?.SetMusicEnabled(isOn);
        }
    }
}
