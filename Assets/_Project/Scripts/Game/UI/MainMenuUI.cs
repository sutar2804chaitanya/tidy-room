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
            var pm=ProgressionManager.Instance;
            var level=rooms.Current;
            var frame=Pic(transform,"round",0,110,678,564,Cream);
            var inset=Pic(frame.transform,"round",0,47,626,405,Color.white);
            inset.gameObject.AddComponent<RectMask2D>();
            var preview=Pic(inset.transform,"photo",0,0,626,950,Color.white);
            preview.sprite=level.backgroundClean;
            int done=Mathf.RoundToInt(pm.BestFraction(level.levelId)*100);
            Text(frame.transform,$"{level.levelTitle}    Best {done}%",0,-215,630,80,35,Ink);
            var bear=new GameObject("Teddy",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            bear.transform.SetParent(frame.transform,false);
            bear.rectTransform.sizeDelta=new Vector2(228,228);
            bear.rectTransform.anchoredPosition=new Vector2(-306,-115);
            bear.texture=teddy;
            bear.uvRect=new Rect(.5f,.5f,.5f,.5f);
            transform.Find("PlayButton").GetComponentInChildren<TMP_Text>().text=$"PLAY    {rooms.Rooms.IndexOf(level)+1}";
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
            }
        }

        public void RefreshUI()
        {
            if (ProgressionManager.Instance == null) return;

            if (coinsText != null)
            {
                coinsText.text = $"{ProgressionManager.Instance.Data.coins} coins";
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
                    dailyStatusText.text = doneToday ? "Done for today" : $"Daily: +{mgr.BonusCoinReward} Coins";
                }
            }
        }

        void OpenMissions()
        {
            var pm=ProgressionManager.Instance;
            pm.RefreshCalendar();
            var d=pm.Data;
            if(missions) Destroy(missions);
            var bg=Pic(transform.parent,"round",0,0,3200,3200,new Color(.16f,.08f,.22f,.74f));
            missions=bg.gameObject;
            bg.raycastTarget=true;
            Pic(bg.transform,"round",0,0,890,820,Cream);
            Text(bg.transform,"Weekly Missions",0,285,820,90,52,Ink);
            void ActionRow(string title,int y,UnityEngine.Events.UnityAction action)
            {
                var row=Pic(bg.transform,"round",0,y,720,118,Green);
                row.raycastTarget=true;
                row.gameObject.AddComponent<Button>().onClick.AddListener(action);
                Text(row.transform,title,0,0,676,100,32,Color.white);
            }
            ActionRow(d.weeklyRoomsMissionClaimed?"Rooms reward claimed":$"Finish 5 rooms     {d.weeklyRoomsCompleted}/5",100,()=>{pm.ClaimWeeklyRoomsMission();RefreshUI();OpenMissions();});
            ActionRow(d.weeklyItemsMissionClaimed?"Cleaning reward claimed":$"Clean 20 items     {d.weeklyItemsCleaned}/20",-60,()=>{pm.ClaimWeeklyItemsMission();RefreshUI();OpenMissions();});
            ActionRow("Back",-263,()=>Destroy(missions));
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
