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
    /// Connects gameplay HUD elements (goal cards, progress bar, timer, clues, hint, undo, rotate, pause).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text itemsGoalText;
        [SerializeField] private TMP_Text stainsGoalText;
        [SerializeField] private TMP_Text dustbinGoalText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text clueText;
        [SerializeField] private Slider progressBar;
        [SerializeField] private GameObject rotateButtonObj;
        [SerializeField] private GameObject cluePanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private string mainMenuSceneName = "00_MainMenu";

        private Image thirdGoalIcon;
        private readonly Image[] goalPlates=new Image[2], goalIcons=new Image[2];
        private TMP_Text balance;
        private int shownBalance=-1;
        private bool itemsComplete, stainsComplete;
        private Transform clueSticker,clueLabel;
        private Transform undoFace,hintFace,clueFace;
        private void Start()
        {
            if (rotateButtonObj != null) rotateButtonObj.SetActive(false);
            var pm = ProgressionManager.Instance;
            if (pm && pausePanel && pausePanel.transform.Find("PauseSound"))
            {
                var sound = pausePanel.transform.Find("PauseSound").GetComponent<Toggle>();
                sound.SetIsOnWithoutNotify(pm.Data.soundEnabled);
                sound.onValueChanged.AddListener(pm.SetSoundEnabled);
                var music = pausePanel.transform.Find("PauseMusic").GetComponent<Toggle>();
                music.SetIsOnWithoutNotify(pm.Data.musicEnabled);
                music.onValueChanged.AddListener(pm.SetMusicEnabled);
            }
            StylePause();
            RefreshCluesAndTimer();
            StyleHUD();
        }

        void StylePause()
        {
            var panel = pausePanel.transform;
            var card = Modal(pausePanel,922,1350);
            var title = panel.Find("PauseTitle").GetComponent<TMP_Text>();
            title.transform.SetParent(card,false);
            FitLabel(title,63,510,618,140,75);
            title.text="Take a break";
            Badge(card,Sticker.Home,-302,510,147);
            var music=panel.Find("PauseMusic").GetComponent<Toggle>();
            var sound=panel.Find("PauseSound").GetComponent<Toggle>();
            music.transform.SetParent(card,false);
            sound.transform.SetParent(card,false);
            Switch(music,"Music",RoomSprites.Get(Sticker.Music),288);
            Switch(sound,"Sound",RoomSprites.Get(Sticker.Sound),112);
            Existing(panel,"ResumeBtn","Resume",0,-105,760,154,Green,62).transform.SetParent(card,false);
            Existing(panel,"PauseRestartBtn","Restart room",0,-287,662,142,Honey,51).transform.SetParent(card,false);
            Existing(panel,"PauseHomeBtn","Home",0,-462,493,133,Lilac,48).transform.SetParent(card,false);
        }

        private void RefreshCluesAndTimer()
        {
            if (levelManager == null) return;

            if (timerText != null)
            {
                timerText.gameObject.SetActive(levelManager.timedModeEnabled);
            }

            if (titleText != null && levelManager.currentLevel != null)
            {
                titleText.text = $"{levelManager.currentLevel.number}   {levelManager.currentLevel.levelTitle}";
            }

            if (clueText != null && levelManager.currentLevel != null)
            {
                LevelData data = levelManager.currentLevel;
                var close = cluePanel.transform.Find("CloseClueBtn").GetComponent<Button>();
                var paper = Modal(cluePanel,938,1310);
                Badge(paper,Sticker.Clue,-285,523,178);
                Text(paper,"Room clues",65,522,550,135,78,Ink);
                Text(paper,data.levelTitle,0,388,828,86,54,Ink);
                clueText.transform.SetParent(paper,false);
                FitLabel(clueText,0,233,797,226,44,true);
                clueText.text = data.chapterStory;
                for (int i=0; i<data.clues.Count; i++)
                {
                    var clue = data.clues[i];
                    var item = data.items.Find(x=>x.itemId==clue.targetItemId);
                    float y = (data.clues.Count==1 ? -140 : -12-i*235);
                    var row = Pic(paper,"round",0,y,820,215,i==0 ? Blush : Mint).transform;
                    Pic(row,"dot",-304,0,158,158,Cream);
                    if (item!=null) Art(row,item.sprite,-304,0,120,120);
                    var copy = Text(row,clue.description,74,0,589,200,40,Ink);
                    copy.alignment=TextAlignmentOptions.MidlineLeft;
                }
                close.transform.SetParent(paper,false);
                Dress(close,"Got it!",0,-493,621,151,Green,61);
            }
        }

        void StyleHUD()
        {
            var header = titleText.transform.parent;
            Place(header,0,-139,1020,229,1);
            Surface(header,Cream);
            FitLabel(titleText,-34,61,604,92,53);
            if (!levelManager.timedModeEnabled && ProgressionManager.Instance)
            {
                var purse=Pic(header,"round",384,61,205,72,Blush);
                Badge(purse.transform,Sticker.Coin,-62,1,72);
                balance=Text(purse.transform,"",32,1,129,63,37,Ink);
                balance.name="GameCoins";
                ShowBalance();
            }
            FitLabel(timerText,399,61,176,76,40);
            FitLabel(progressText,324,2,163,53,35);
            var progress = progressBar.transform;
            Place(progress,-52,2,566,26);
            progressBar.interactable=false;
            progressBar.transition=Selectable.Transition.None;
            progressBar.handleRect.gameObject.SetActive(false);
            var track = Surface(progress.Find("Background"),Blush);
            var fill = Pic(track.transform,"round",0,0,0,0,Green);
            fill.pixelsPerUnitMultiplier=3;
            progressBar.fillRect=fill.rectTransform;
            var texts = new[]{itemsGoalText,stainsGoalText,dustbinGoalText};
            var icons = new[]{ RoomSprites.Get(Sticker.Toys), RoomSprites.Get(Sticker.Clean), RoomSprites.Get(Prop.Bin) };
            for (int i=0;i<texts.Length;i++)
            {
                var slot = texts[i].transform.parent;
                var goal=Surface(slot,Blush);
                Place(slot,(i-1)*315,-60,298,71);
                var art=Art(slot,icons[i],-102,0,69,69);
                if (i<2)
                {
                    goalPlates[i]=goal;
                    goalIcons[i]=art;
                    SetGoalState(i,i==0?itemsComplete:stainsComplete);
                }
                else
                {
                    thirdGoalIcon=art;
                    UpdateThirdGoal(0);
                }
                FitLabel(texts[i],38,0,214,64,33);
            }
            Dress(header.Find("PauseBtn").GetComponent<Button>(),"II",-433,45,106,108,Honey,53);
            var message=transform.Find("MessageBar");
            Place(message,-157,-327,705,117,1);
            Surface(message,Cream);
            Place(statusText.transform,-157,-327,663,109,1);
            Style(statusText,35,Ink);
            var mascot=transform.Find("CatMascotBadge");
            Place(mascot,364,-327,292,117,1);
            Surface(mascot,Blush);
            Place(mascot.Find("MascotIcon"),-99,0,119,119);
            FitLabel(mascot.Find("MascotSpeech").GetComponent<TMP_Text>(),42,0,196,101,31);
            undo=transform.Find("UndoBtn").GetComponent<Button>();
            hint=transform.Find("HintBtn").GetComponent<Button>();
            clues=transform.Find("ClueBtn").GetComponent<Button>();
            Dress(undo,"Undo",-346,119,306,142,Lilac,45,0);
            Dress(rotateButtonObj.GetComponent<Button>(),"Rotate",-126,119,240,142,Mint,43,0);
            Dress(hint,"Hint",0,119,306,142,Honey,42,0);
            FitLabel(hint.GetComponentInChildren<TMP_Text>(),-58,4,101,101,42);
            hintCoin=Badge(hint.transform,Sticker.Coin,20,4,61);
            price=Text(hint.transform,"",83,4,60,98,39,Ink);
            RefreshHint();
            Dress(clues,"Clues",346,119,306,142,Green,45,0);
            clueSticker=Badge(clues.transform,Sticker.Clue,-90,4,95).transform;
            clueLabel=clues.GetComponentInChildren<TMP_Text>().transform;
            undoFace=undo.transform.Find("ButtonFace");
            hintFace=hint.transform.Find("ButtonFace");
            clueFace=clues.transform.Find("ButtonFace");
            FitLabel(clues.GetComponentInChildren<TMP_Text>(),36,4,191,112,45);
            clues.GetComponentInChildren<TMP_Text>().color=Color.white;
        }

        private void OnEnable()
        {
            if (levelManager == null) return;
            levelManager.OnProgressChanged += UpdateProgress;
            levelManager.OnGoalsUpdated += UpdateGoalCards;
            levelManager.OnStatusMessage += UpdateStatus;
            levelManager.OnTimerUpdated += UpdateTimer;
            levelManager.OnItemSelected += HandleItemSelected;
        }

        private void OnDisable()
        {
            if (levelManager == null) return;
            levelManager.OnProgressChanged -= UpdateProgress;
            levelManager.OnGoalsUpdated -= UpdateGoalCards;
            levelManager.OnStatusMessage -= UpdateStatus;
            levelManager.OnTimerUpdated -= UpdateTimer;
            levelManager.OnItemSelected -= HandleItemSelected;
        }

        Button undo,hint,clues;
        Image hintCoin;
        TMP_Text price;
        void RefreshHint()
        {
            bool free=ProgressionManager.Instance && !ProgressionManager.Instance.Data.freeHintUsed;
            hintCoin.enabled=!free;
            price.text=free?"Free":"20";
            FitLabel(price,free?55:83,4,free?111:60,98,free?36:39);
        }
        private void HandleItemSelected(Core.DragDrop.DraggableItem2D item)
        {
            if (rotateButtonObj != null)
            {
                bool turn=item != null && !item.IsPlaced && item.allowRotation;
                if (turn==rotateButtonObj.activeSelf) return;
                rotateButtonObj.SetActive(turn);
                if(turn) GetComponent<PipGuide>()?.ExplainTurn(rotateButtonObj.transform);
                if (!undo) return;
                Place(undo.transform,turn?-382:-346,119,turn?243:306,142,0);
                Place(hint.transform,turn?126:0,119,turn?240:306,142,0);
                Place(clues.transform,turn?382:346,119,turn?243:306,142,0);
                Place(undoFace,0,4,turn?230:293,122);
                Place(hintFace,0,4,turn?227:293,122);
                Place(clueFace,0,4,turn?230:293,122);
                clueSticker.gameObject.SetActive(!turn);
                Place(clueLabel,turn?0:36,4,191,112);
            }
        }

        public void OnHintClicked()
        {
            levelManager?.RequestHint();
            RefreshHint();
            ShowBalance();
        }

        private void ShowBalance()
        {
            if (!balance || !ProgressionManager.Instance) return;
            int coins=ProgressionManager.Instance.Data.coins;
            if (shownBalance==coins) return;
            shownBalance=coins;
            balance.text=coins.ToString();
        }
        public void OnRotateClicked() => levelManager?.RotateSelectedItem();
        public void OnUndoClicked() => levelManager?.UndoLastPlacement();

        public void OnPauseClicked()
        {
            if (pausePanel != null) pausePanel.SetActive(true);
            levelManager?.SetPaused(true);
        }

        public void OnResumeClicked()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            levelManager?.SetPaused(false);
        }

        public void HandleBack()
        {
            if (cluePanel != null && cluePanel.activeSelf) OnToggleCluePanel();
            else if (pausePanel != null && pausePanel.activeSelf) OnResumeClicked();
            else OnPauseClicked();
        }

        public void OnToggleCluePanel()
        {
            if (cluePanel == null) return;
            cluePanel.SetActive(!cluePanel.activeSelf);
            levelManager?.SetPaused(cluePanel.activeSelf);
        }

        public void OnRestartClicked()
        {
            levelManager?.SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnHomeClicked()
        {
            levelManager?.SetPaused(false);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void UpdateProgress(int done, int total)
        {
            if (progressText != null) progressText.text = $"{done} / {total}";
            if (progressBar != null && total > 0)
            {
                progressBar.value = done / (float)total;
            }
        }

        private void UpdateGoalCards(int itemsDone, int itemsTotal, int stainsDone, int stainsTotal, int binsPending)
        {
            if (itemsGoalText != null) itemsGoalText.text = $"Items  {itemsDone}/{itemsTotal}";
            if (stainsGoalText != null) stainsGoalText.text = $"Stains  {stainsDone}/{stainsTotal}";
            itemsComplete=itemsDone==itemsTotal;
            stainsComplete=stainsDone==stainsTotal;
            SetGoalState(0,itemsComplete);
            SetGoalState(1,stainsComplete);
            UpdateThirdGoal(binsPending);
        }

        void SetGoalState(int index,bool complete)
        {
            var plate=goalPlates[index];
            if (!plate) return;
            plate.color=complete ? Mint : Blush;
            goalIcons[index].sprite=complete ? Icon("check") : RoomSprites.Get(index==0 ? Sticker.Toys : Sticker.Clean);
            goalIcons[index].color=complete ? Green : Color.white;
        }

        void UpdateThirdGoal(int binsPending)
        {
            if (!dustbinGoalText || !levelManager) return;
            if (thirdGoalIcon)
                thirdGoalIcon.sprite=levelManager.HasBin ? RoomSprites.Get(Prop.Bin) :
                    RoomSprites.Get(levelManager.HasKeepsake ? Sticker.Star : Sticker.Clue);
            dustbinGoalText.text=levelManager.HasBin ? (binsPending>0 ? "Auto empty" : "Bin ready")
                : (levelManager.HasKeepsake ? "Found!" : "Keepsake");
        }

        private void UpdateStatus(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }

        int shownSecond = -1;
        private void UpdateTimer(float secondsRemaining)
        {
            if (timerText == null || shownSecond == Mathf.CeilToInt(secondsRemaining)) return;
            shownSecond=Mathf.CeilToInt(secondsRemaining);
            secondsRemaining=Mathf.Max(0,shownSecond);
            int mins = (int)secondsRemaining / 60;
            int secs = (int)secondsRemaining % 60;
            timerText.text = $"{mins:00}:{secs:00}";
        }
    }
}
