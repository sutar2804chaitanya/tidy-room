using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        private void Start()
        {
            RefreshUI();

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
                    dailyStatusText.text = doneToday ? "Done for today" : $"Daily: +{mgr.BonusCoinReward} Coins";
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
