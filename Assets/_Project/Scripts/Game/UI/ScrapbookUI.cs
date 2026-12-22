using System.Text;
using TidyRoom.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace TidyRoom.UI
{
    /// <summary>
    /// Displays all hidden story memories unlocked by the player.
    /// </summary>
    public class ScrapbookUI : MonoBehaviour
    {
        [SerializeField] private Text storiesListText;

        private void OnEnable()
        {
            RefreshScrapbook();
        }

        public void RefreshScrapbook()
        {
            if (storiesListText == null || ProgressionManager.Instance == null) return;

            var stories = ProgressionManager.Instance.Data.foundStories;
            var legacyIds = ProgressionManager.Instance.Data.foundStoryIds;

            if (stories.Count == 0 && legacyIds.Count == 0)
            {
                storiesListText.text = "No hidden memories found yet. Look carefully while cleaning!";
                return;
            }

            StringBuilder sb = new StringBuilder();
            if (stories.Count > 0)
            {
                foreach (var entry in stories)
                {
                    string prefix = string.IsNullOrEmpty(entry.levelTitle) ? "" : $"[{entry.levelTitle}] ";
                    sb.AppendLine($"• {prefix}{entry.snippet}");
                }
            }
            else
            {
                foreach (string storyId in legacyIds)
                {
                    sb.AppendLine($"• {storyId}");
                }
            }
            storiesListText.text = sb.ToString();
        }
    }
}
