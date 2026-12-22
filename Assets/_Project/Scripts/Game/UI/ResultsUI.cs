using System.Collections;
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

        Texture2D before,after;
        void OnDestroy()
        {
            if(before) Destroy(before);
            if(after) Destroy(after);
        }

        private void ShowResults(LevelScoreResult result)
        {
            if(levelManager.currentLevel && beforeAfterSlider && panelRoot)
            {
                int n=levelManager.currentLevel.number;
                before=RoomPhotos.Read(n,false);
                after=RoomPhotos.Read(n,true);
                if(before && after)
                {
                    var img=new GameObject("Comparison",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                    img.transform.SetParent(panelRoot.transform,false);
                    img.rectTransform.sizeDelta=new Vector2(219,292);
                    img.rectTransform.anchoredPosition=new Vector2(222,168);
                    img.texture=before;
                    var mask=new GameObject("Reveal",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
                    mask.SetParent(img.transform,false);
                    mask.anchorMin=Vector2.zero;
                    mask.anchorMax=Vector2.one;
                    mask.sizeDelta=Vector2.zero;
                    var clean=new GameObject("After",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                    clean.transform.SetParent(mask,false);
                    clean.texture=after;
                    clean.rectTransform.anchorMin=clean.rectTransform.anchorMax=clean.rectTransform.pivot=new Vector2(0,.5f);
                    clean.rectTransform.sizeDelta=img.rectTransform.sizeDelta;
                    clean.rectTransform.anchoredPosition=Vector2.zero;
                    beforeAfterSlider.onValueChanged.AddListener(v=>mask.anchorMax=new Vector2(v,1));
                }
            }
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                CanvasGroup cg = panelRoot.GetComponent<CanvasGroup>();
                if (cg != null) StartCoroutine(JuiceEffects.FadeCanvasGroup(cg, 0f, 1f, 0.25f));
            }

            bool hasNext = !LevelSessionContext.IsDailyChallenge && GetNextLevel() != null;
            if (titleText != null) titleText.text = LevelSessionContext.IsDailyChallenge ? "Daily Tidy!" : hasNext ? "Congratulations!" : "All rooms tidy!";

            if (beforeAfterSlider != null)
            {
                beforeAfterSlider.gameObject.SetActive(true);
                beforeAfterSlider.SetValueWithoutNotify(1f);
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(hasNext);
            }

            if (replayButton != null)
            {
                TMP_Text lbl = replayButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = "Replay";
            }

            int coins = levelManager != null && levelManager.currentLevel != null ? levelManager.AwardedCoins : 50;
            if (scoreBreakdownText != null)
            {
                scoreBreakdownText.text =
                    $"Total: {result.totalScore}%\n" +
                    $"Accuracy: {result.accuracyScore}/50\n" +
                    $"Clue Match: {result.clueMatchScore}/30\n" +
                    $"Style: {result.styleScore}/20";
            }

            StartCoroutine(AnimateStarsAndCoins(result.stars, coins));
        }

        private IEnumerator AnimateStarsAndCoins(int targetStars, int targetCoins)
        {
            if (starsText != null)
            {
                starsText.text = "0 / 3 Stars";
                for (int s = 1; s <= targetStars; s++)
                {
                    yield return new WaitForSecondsRealtime(0.28f);
                    starsText.text = $"{s} / 3 Stars";
                    starsText.transform.localScale = Vector3.one * 1.28f;
                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.unscaledDeltaTime * 5f;
                        starsText.transform.localScale = Vector3.Lerp(Vector3.one * 1.28f, Vector3.one, t);
                        yield return null;
                    }
                }
            }

            if (coinsEarnedText != null)
            {
                float elapsed = 0f;
                float dur = 0.65f;
                while (elapsed < dur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    int shown = Mathf.RoundToInt(Mathf.Lerp(0f, targetCoins, Mathf.Clamp01(elapsed / dur)));
                    coinsEarnedText.text = $"+{shown} Coins";
                    yield return null;
                }
                coinsEarnedText.text = $"+{targetCoins} Coins";
            }
        }

        private void ShowTimeUp()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                CanvasGroup cg = panelRoot.GetComponent<CanvasGroup>();
                if (cg != null) StartCoroutine(JuiceEffects.FadeCanvasGroup(cg, 0f, 1f, 0.25f));
            }

            if (titleText != null) titleText.text = "Time's Up!";
            if (starsText != null) starsText.text = "Try Again";
            if (coinsEarnedText != null) coinsEarnedText.text = "";
            if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);
            if (beforeAfterSlider != null) beforeAfterSlider.gameObject.SetActive(false);
            panelRoot.transform.Find("BeforeAfterLabel")?.gameObject.SetActive(false);
            if(scoreBreakdownText) scoreBreakdownText.rectTransform.anchoredPosition=new Vector2(0,160);

            if (replayButton != null)
            {
                TMP_Text lbl = replayButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = "Try Again";
            }

            if (scoreBreakdownText != null)
            {
                scoreBreakdownText.text = "Almost there! Tap Try Again or switch to Relaxed Mode.";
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
