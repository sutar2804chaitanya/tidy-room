using System.Collections.Generic;
using Core.VFX;
using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    /// <summary>
    /// Displays the end-of-level score breakdown, stars, Before/After slider, and Next Level button.
    /// </summary>
    public class ResultsUI : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private BeforeAfterController beforeAfterController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private TMP_Text scoreBreakdownText;
        [SerializeField] private Slider beforeAfterSlider;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private List<LevelData> orderedLevels = new List<LevelData>();
        [SerializeField] private string mainMenuSceneName = "00_MainMenu";

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);

            if (beforeAfterSlider != null && beforeAfterController != null)
            {
                beforeAfterSlider.onValueChanged.AddListener(beforeAfterController.SetReveal);
            }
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

        private void ShowResults(LevelScoreResult result)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                CanvasGroup cg = panelRoot.GetComponent<CanvasGroup>();
                if (cg != null) StartCoroutine(JuiceEffects.FadeCanvasGroup(cg, 0f, 1f, 0.25f));
            }

            if (titleText != null)
            {
                titleText.text = "Room Tidy!";
            }

            if (beforeAfterSlider != null)
            {
                beforeAfterSlider.gameObject.SetActive(true);
                beforeAfterSlider.SetValueWithoutNotify(1f);
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(GetNextLevel() != null);
            }

            if (starsText != null)
            {
                starsText.text = $"{result.stars} / 3 Stars";
            }

            if (scoreBreakdownText != null)
            {
                int coins = levelManager != null && levelManager.currentLevel != null ? levelManager.currentLevel.coinReward : 50;
                scoreBreakdownText.text =
                    $"Total: {result.totalScore}%  |  +{coins} Coins\n" +
                    $"Accuracy: {result.accuracyScore}/50\n" +
                    $"Clue Match: {result.clueMatchScore}/30\n" +
                    $"Style: {result.styleScore}/20";
            }
        }

        private void ShowTimeUp()
        {
            if (panelRoot != null) panelRoot.SetActive(true);

            if (titleText != null)
            {
                titleText.text = "Time's Up!";
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(false);
            }

            if (beforeAfterSlider != null)
            {
                beforeAfterSlider.gameObject.SetActive(false);
            }

            if (starsText != null)
            {
                starsText.text = "Try Again!";
            }

            if (scoreBreakdownText != null)
            {
                scoreBreakdownText.text = "Almost there! Tap Replay to try again or switch to Relaxed Mode.";
            }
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
