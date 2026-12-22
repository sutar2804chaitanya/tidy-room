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
    public class MainMenuUI : MonoBehaviour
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
        GameObject missions;
        private void Start()
        {
            RefreshUI();
            StyleHome();
            transform.Find("BottomNavBar/NavHomeBtn").GetComponent<Button>().onClick.AddListener(OpenMissions);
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
            Badge(top,Sticker.Gift,-439,0,105);
            FitLabel(streakText,-270,0,247,101,39);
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
            Text(logo,"Every mess has a story",0,-63,712,84,44,Ink);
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
            Text(frame,$"{done}%",218,-255,134,66,36,Ink);
            var bear=new GameObject("Teddy",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            bear.transform.SetParent(frame,false);
            Place(bear.transform,-354,-115,266,266);
            bear.texture=teddy;
            bear.uvRect=new Rect(.5f,.5f,.5f,.5f);
            bear.raycastTarget=false;
            var play=Existing(transform,"PlayButton",$"PLAY   {level.number}",0,-335,715,165,Green,69);
            Pic(play.transform,"play",-235,5,116,112,Cream).name="HomePlayIcon";
            transform.Find("DailyReward").gameObject.SetActive(false);
            var daily=Existing(transform,"DailyButton","Daily Tidy",0,-530,715,145,Honey,53);
            Badge(daily.transform,Sticker.Gift,-274,6,131);
            Place(daily.GetComponentInChildren<TMP_Text>().transform,-66,5,300,105);
            dailyStatusText.transform.SetParent(daily.transform,false);
            FitLabel(dailyStatusText,210,6,243,100,39);

            var nav=transform.Find("BottomNavBar");
            Surface(nav,Cream);
            Place(nav,0,158,1026,253,0);
            void Nav(string id,string copy,Sticker sticker,float x,Color color)
            {
                var b=Existing(nav,id,copy,x,0,232,211,color,38);
                Badge(b.transform,sticker,0,35,138);
                FitLabel(b.GetComponentInChildren<TMP_Text>(),0,-53,210,74,38);
            }
            Nav("NavShopBtn","Shop",Sticker.Shop,-369,Blush);
            Nav("NavHomeBtn","Missions",Sticker.Missions,-123,Honey);
            Nav("NavScrapbookBtn","Album",Sticker.Album,123,Mint);
            Nav("NavSettingsBtn","Settings",Sticker.Settings,369,Lilac);
            transform.parent.Find("DecorShopPanel/ShopBackBtn").GetComponent<Button>().onClick.AddListener(RefreshUI);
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
            Existing(panel,"SettingsBackBtn","Back",0,-779,547,150,Green,55);
        }

        public void RefreshUI()
        {
            if (ProgressionManager.Instance == null) return;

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
                Text(bg.transform,"New goals every Monday",0,643,850,97,47,Ink);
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
                        if(n==0) pm.ClaimWeeklyRoomsMission();
                        else pm.ClaimWeeklyItemsMission();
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
            if(!Input.GetKeyDown(KeyCode.Escape)) return;
            var intro=rooms.transform.Find("Intro");
            if(intro && intro.gameObject.activeInHierarchy) { Destroy(intro.gameObject); return; }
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
            ProgressionManager.Instance?.ResetProgress();
            RefreshUI();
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
