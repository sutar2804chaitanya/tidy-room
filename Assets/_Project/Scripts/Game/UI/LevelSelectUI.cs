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
            for (int i = 0; i < levelButtons.Count && i < levels.Count; i++)
            {
                Button btn = levelButtons[i];
                if (btn == null) continue;

                bool unlocked = IsLevelUnlocked(i);
                int stars = GetBestStarsForLevel(i);
                btn.interactable = unlocked;

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    string starStr = stars > 0 ? $" [{stars}/3]" : "";
                    string lockStr = unlocked ? "" : " (Locked)";
                    label.text = $"{i + 1}. {levels[i].levelTitle}{starStr}{lockStr}";
                }

                Transform thumbT = btn.transform.Find("RoomThumb");
                if (thumbT != null)
                {
                    Image thumb = thumbT.GetComponent<Image>();
                    if (thumb != null && levels[i].backgroundClean != null)
                    {
                        thumb.sprite = levels[i].backgroundClean;
                        thumb.color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.8f);
                    }
                }
            }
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
