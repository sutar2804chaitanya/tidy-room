using System.Collections.Generic;
using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    /// <summary>
    /// Lets the player pick from Levels 1-24 (with lock states & star counts)
    /// and optional Timed Mode, passing the chosen LevelData into LevelSessionContext.
    /// </summary>
    public class LevelSelectUI : MonoBehaviour
    {
        [SerializeField] private List<LevelData> levels = new List<LevelData>();
        [SerializeField] private List<Button> levelButtons = new List<Button>();
        [SerializeField] private string gameplaySceneName = "01_Gameplay";
        [SerializeField] private bool timedMode;

        private void OnEnable()
        {
            RefreshLevelMap();
        }

        public void RefreshLevelMap()
        {
            int currentIdx = GetCurrentUnlockedIndex();
            for (int i = 0; i < levelButtons.Count && i < levels.Count; i++)
            {
                Button btn = levelButtons[i];
                if (btn == null) continue;

                bool unlocked = IsLevelUnlocked(i);
                bool isCurrent = unlocked && i == currentIdx;
                int stars = GetBestStarsForLevel(i);
                bool completed = stars > 0;
                btn.interactable = unlocked;

                // Polaroid card tint: yellow (current), cream (unlocked/done), muted (locked)
                Image cardBg = btn.GetComponent<Image>();
                if (cardBg != null)
                {
                    if (isCurrent) cardBg.color = new Color(1.0f, 0.90f, 0.42f);
                    else if (unlocked) cardBg.color = new Color(1.0f, 0.97f, 0.92f);
                    else cardBg.color = new Color(0.86f, 0.84f, 0.82f);
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    string badge = stars >= 3 ? " [CROWN 3/3]" : (completed ? $" [DONE {stars}/3]" : (isCurrent ? " [PLAY]" : " [LOCKED]"));
                    label.text = $"{i + 1}. {levels[i].levelTitle}\n{levels[i].chapterName} • {levels[i].difficultyLabel}{badge}";
                    label.color = new Color(0.29f, 0.17f, 0.37f);
                }

                Transform thumbT = btn.transform.Find("RoomThumb");
                if (thumbT != null)
                {
                    Image thumb = thumbT.GetComponent<Image>();
                    if (thumb != null && levels[i].backgroundClean != null)
                    {
                        thumb.sprite = levels[i].backgroundClean;
                        thumb.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.78f);
                    }
                }
            }
        }

        private int GetCurrentUnlockedIndex()
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (IsLevelUnlocked(i) && GetBestStarsForLevel(i) == 0)
                {
                    return i;
                }
            }
            return 0;
        }

        public void SetTimedMode(bool enabled)
        {
            timedMode = enabled;
        }

        public bool IsLevelUnlocked(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return false;
            if (index == 0) return true;
            if (ProgressionManager.Instance == null) return index == 0;

            string previousId = levels[index - 1].levelId;
            return ProgressionManager.Instance.IsLevelCompleted(previousId);
        }

        public void SelectLevelByIndex(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return;
            if (!IsLevelUnlocked(index)) return;

            LevelSessionContext.SetLevel(levels[index], timedMode, isDaily: false);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public int GetBestStarsForLevel(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return 0;
            if (ProgressionManager.Instance == null) return 0;

            string id = levels[index].levelId;
            LevelProgressEntry entry = ProgressionManager.Instance.Data.levelProgress.Find(p => p.levelId == id);
            return entry != null ? entry.bestStars : 0;
        }
    }
}
