using System.Text;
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
            RefreshCluesAndTimer();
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
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(data.chapterStory);
                sb.AppendLine(data.mechanicTag);
                if (data.clues != null && data.clues.Count > 0)
                {
                    foreach (ClueEntry clue in data.clues)
                    {
                        sb.AppendLine($"• {clue.description}");
                    }
                }
                else
                {
                    sb.AppendLine("Place every item in its matching furniture spot!");
                }
                clueText.text = sb.ToString();
            }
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

        private void HandleItemSelected(Core.DragDrop.DraggableItem2D item)
        {
            if (rotateButtonObj != null)
            {
                rotateButtonObj.SetActive(item != null && !item.IsPlaced && item.allowRotation);
            }
        }

        public void OnHintClicked() => levelManager?.RequestHint();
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
            if (itemsGoalText != null) itemsGoalText.text = $"Items\n{itemsDone}/{itemsTotal}";
            if (stainsGoalText != null) stainsGoalText.text = $"Stains\n{stainsDone}/{stainsTotal}";
            if (dustbinGoalText != null) dustbinGoalText.text = binsPending > 0 ? $"Bin\nAuto-empty" : "Dustbin\nReady";
        }

        private void UpdateStatus(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }

        private void UpdateTimer(float secondsRemaining)
        {
            if (timerText == null) return;
            int mins = Mathf.FloorToInt(secondsRemaining / 60f);
            int secs = Mathf.FloorToInt(secondsRemaining % 60f);
            timerText.text = $"{mins:00}:{secs:00}";
        }
    }
}
