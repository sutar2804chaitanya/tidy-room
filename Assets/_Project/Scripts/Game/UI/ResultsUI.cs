using System.Collections;
using System.Collections.Generic;
using static TidyRoom.UI.RoomArt;
using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    /// <summary>
    /// Lives on an ALWAYS-ACTIVE GameObject (ResultsController) so it always receives
    /// OnLevelFinished and OnLevelFailed, while hiding/showing only child panelRoot.
    /// </summary>
    public class ResultsUI : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private BeforeAfterController beforeAfterController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private TMP_Text coinsEarnedText;
        [SerializeField] private TMP_Text scoreBreakdownText;
        [SerializeField] private Slider beforeAfterSlider;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private List<LevelData> orderedLevels = new List<LevelData>();
        [SerializeField] private string mainMenuSceneName = "00_MainMenu";

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);

        }

        private void OnEnable()
        {
            if (levelManager != null)
            {
                levelManager.OnLevelFinished += ShowResults;
                levelManager.OnLevelFailed += ShowTimeUp;
            }
        }

        private void OnDisable()
        {
            if (levelManager != null)
            {
                levelManager.OnLevelFinished -= ShowResults;
                levelManager.OnLevelFailed -= ShowTimeUp;
            }
        }

        Texture2D before,after;
        void OnDestroy()
        {
            if(before) Destroy(before);
            if(after) Destroy(after);
        }

        Transform paper;
        Button home;
        GameObject visitUI;
        PhotoWipe photos;
        readonly Image[] stars = new Image[3];

        private void OpenCard(float height)
        {
            home = panelRoot.transform.Find("MainMenuBtn").GetComponent<Button>();
            panelRoot.transform.Find("BeforeAfterLabel").gameObject.SetActive(false);
            panelRoot.GetComponent<CanvasGroup>().alpha = 1;
            paper = Modal(panelRoot,952,height);
            foreach (var control in new Component[]{ titleText, starsText, coinsEarnedText, scoreBreakdownText,
                nextLevelButton, replayButton, home })
                control.transform.SetParent(paper,false);
            panelRoot.SetActive(true);
        }

        private void ShowResults(LevelScoreResult result)
        {
            OpenCard(1670);
            bool hasNext = !LevelSessionContext.IsDailyChallenge && GetNextLevel() != null;
            FitLabel(titleText,0,719,828,129,82);
            titleText.text = LevelSessionContext.IsDailyChallenge ? "Daily Tidy!" : hasNext ? "Room tidy!" : "All rooms tidy!";
            if (!LevelSessionContext.IsDailyChallenge && ProgressionManager.Instance)
            {
                var person=levelManager.currentLevel.characterName;
                int notes=orderedLevels.FindAll(r=>r.characterName==person &&
                    ProgressionManager.Instance.IsLevelCompleted(r.levelId)).Count;
                FitLabel(titleText,0,750,780,99,70);
                Text(paper,$"{person}    {notes}/3 notes",0,670,700,64,39,Green);
            }
            starsText.gameObject.SetActive(false);
            for (int i=0;i<3;i++)
            {
                stars[i] = Badge(paper,Sticker.Star,(i-1)*172,i==1?562:548,i==1?156:131);
                stars[i].color = new Color(.67f,.59f,.52f,.48f);
            }
            int number = levelManager.currentLevel.number;
            before = RoomPhotos.Read(number,false);
            after = RoomPhotos.Read(number,true);
            photos = new PhotoWipe(paper,"Comparison",109,724,beforeAfterSlider);
            photos.Show(before,after);
            if (!photos.Root.activeSelf)
                Art(paper,levelManager.currentLevel.backgroundClean,0,109,712,700);
            Pic(paper,"round",0,-338,796,96,Blush);
            Badge(paper,Sticker.Coin,-302,-338,83);
            coinsEarnedText.transform.SetAsLastSibling();
            scoreBreakdownText.transform.SetAsLastSibling();
            FitLabel(coinsEarnedText,-173,-338,185,80,50);
            FitLabel(scoreBreakdownText,162,-338,398,78,38);
            scoreBreakdownText.text = $"Score  {result.totalScore}%     Clues  {result.cluesMatched}/{result.totalClues}";
            var visit=ActionButton(paper,"ExploreRoom","Room Comes Alive",0,-471,751,124,Mint,EnterRoom,47);
            Art(visit.transform,RoomSprites.Get(Pose.Wave),-288,6,117,116);
            Place(visit.GetComponentInChildren<TMP_Text>().transform,52,4,592,98);
            Dress(nextLevelButton,"Next Level",0,-611,754,136,Green,56);
            nextLevelButton.gameObject.SetActive(hasNext);
            float y = hasNext ? -747 : -654;
            Dress(replayButton,"Replay",-195,y,359,121,Lilac,45);
            Dress(home,"Home",195,y,359,121,Honey,45);
            StartCoroutine(AnimateStarsAndCoins(result.stars,levelManager.AwardedCoins));
        }

        private IEnumerator AnimateStarsAndCoins(int count,int coins)
        {
            int popped=0;
            for (float t=0;t<1;t+=Time.unscaledDeltaTime*1.25f)
            {
                if(popped<count && t>=popped*.21f)
                {
                    Core.Audio.AudioManager.Instance?.AwardStar();
                    popped++;
                }
                for (int i=0;i<count;i++)
                {
                    float p = Mathf.Clamp01((t-i*.21f)*2.8f);
                    stars[i].transform.localScale = Vector3.one * (1+.23f*Mathf.Sin(p*Mathf.PI));
                    if (p>0) stars[i].color=Color.white;
                }
                coinsEarnedText.SetText("+{0}",Mathf.RoundToInt(coins*t));
                yield return null;
            }
            for (int i=0;i<count;i++)
            {
                stars[i].color=Color.white;
                stars[i].transform.localScale=Vector3.one;
            }
            coinsEarnedText.text = $"+{coins}";
            if(coins>0) Core.Audio.AudioManager.Instance?.AwardCoins();
        }

        void EnterRoom()
        {
            if (!visitUI)
            {
                visitUI=new GameObject("Visit",typeof(RectTransform));
                var rt=(RectTransform)visitUI.transform;
                rt.SetParent(transform,false);
                rt.anchorMin=Vector2.zero;
                rt.anchorMax=Vector2.one;
                rt.offsetMax=rt.offsetMin=Vector2.zero;
                var top=Pic(rt,"round",0,0,994,201,Cream);
                Place(top.transform,0,-160,994,201,1);
                Badge(top.transform,Sticker.Star,-390,12,153);
                Text(top.transform,"Room Comes Alive",74,41,776,103,68,Ink);
                bool decorated=ProgressionManager.Instance && ProgressionManager.Instance.Data.equippedDecorIds.Count>0;
                Text(top.transform,decorated ? "Tap objects or drag your decor" : "Tap things in the room to play",65,-47,776,80,43,Ink);
                var back=ActionButton(rt,"RoomResults","Back to results",0,0,722,154,Honey,LeaveRoom,54);
                Place(back.transform,0,156,722,154,0);
            }
            panelRoot.SetActive(false);
            visitUI.SetActive(true);
            levelManager.FinishedRoom.SetExploring(true);
        }

        void LeaveRoom()
        {
            var room=levelManager.FinishedRoom;
            room.SetExploring(false);
            visitUI.SetActive(false);
            if (room.Rearranged && before)
            {
                try
                {
                    int n=levelManager.currentLevel.number;
                    RoomPhotos.UpdateAfter(n);
                    var changed=RoomPhotos.Read(n,true);
                    if (changed)
                    {
                        Destroy(after);
                        after=changed;
                        photos.Show(before,after);
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("Room photo unavailable. "+e.Message); }
            }
            panelRoot.SetActive(true);
        }

        void Update()
        {
            if (visitUI && visitUI.activeSelf && Input.GetKeyDown(KeyCode.Escape)) LeaveRoom();
        }

        private void ShowTimeUp()
        {
            OpenCard(1120);
            FitLabel(titleText,0,420,818,120,79);
            titleText.text = "Time's up!";
            Art(paper,RoomSprites.Get(Pose.Crouch),0,170,370,330);
            starsText.gameObject.SetActive(false);
            coinsEarnedText.gameObject.SetActive(false);
            nextLevelButton.gameObject.SetActive(false);
            beforeAfterSlider.gameObject.SetActive(false);
            FitLabel(scoreBreakdownText,0,-71,810,155,47,true);
            scoreBreakdownText.text = $"You placed {levelManager.ItemsPlaced} of {levelManager.TotalItems} items.\n" +
                "Play untimed in My Rooms.";
            Dress(replayButton,"Try again",0,-261,678,141,Green,55);
            Dress(home,"Home",0,-415,418,114,Honey);
        }

        private LevelData GetNextLevel()
        {
            if (orderedLevels == null || orderedLevels.Count == 0 || levelManager == null || levelManager.currentLevel == null)
            {
                return null;
            }
            int idx = orderedLevels.FindIndex(l => l != null && l.levelId == levelManager.currentLevel.levelId);
            if (idx >= 0 && idx + 1 < orderedLevels.Count)
            {
                return orderedLevels[idx + 1];
            }
            return null;
        }

        public void OnNextLevelClicked()
        {
            LevelData next = GetNextLevel();
            if (next != null)
            {
                LevelSessionContext.SetLevel(next, levelManager.timedModeEnabled, isDaily: false);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else
            {
                OnMainMenuClicked();
            }
        }

        public void OnReplayClicked()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnMainMenuClicked()
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
