using System.Text;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    /// <summary>
    /// Connects gameplay HUD elements (progress, timer, clues, hint, rotate, pause/home).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private Text titleText;
        [SerializeField] private Text progressText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text clueText;
        [SerializeField] private Slider progressBar;
        [SerializeField] private GameObject cluePanel;
        [SerializeField] private string mainMenuSceneName = "00_MainMenu";

        private void Start()
        {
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
                titleText.text = $"{levelManager.currentLevel.characterName}'s {levelManager.currentLevel.levelTitle}";
            }

            if (clueText != null && levelManager.currentLevel != null)
            {
                LevelData data = levelManager.currentLevel;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"{data.characterName}'s {data.levelTitle}");
                if (data.clues != null && data.clues.Count > 0)
                {
                    foreach (ClueEntry clue in data.clues)
                    {
                        sb.AppendLine($"• {clue.description}");
                    }
                }
                else
                {
                    sb.AppendLine("No special clues for this room.");
                }
                clueText.text = sb.ToString();
            }
        }

        private void OnEnable()
        {
            if (levelManager == null) return;
            levelManager.OnProgressChanged += UpdateProgress;
            levelManager.OnStatusMessage += UpdateStatus;
            levelManager.OnTimerUpdated += UpdateTimer;
        }

        private void OnDisable()
        {
            if (levelManager == null) return;
            levelManager.OnProgressChanged -= UpdateProgress;
            levelManager.OnStatusMessage -= UpdateStatus;
            levelManager.OnTimerUpdated -= UpdateTimer;
        }

        public void OnHintClicked() => levelManager?.RequestHint();
        public void OnRotateClicked() => levelManager?.RotateSelectedItem();
        public void OnToggleCluePanel()
        {
            if (cluePanel != null) cluePanel.SetActive(!cluePanel.activeSelf);
        }

        public void OnRestartClicked()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnHomeClicked()
        {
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
