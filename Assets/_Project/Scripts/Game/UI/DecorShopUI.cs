using System;
using System.Collections.Generic;
using TMPro;
using TidyRoom.Gameplay;
using UnityEngine;

namespace TidyRoom.UI
{
    [Serializable]
    public class DecorShopEntry
    {
        public string decorId;
        public string displayName;
        public int coinCost = 50;
    }

    /// <summary>
    /// Simple cosmetic Decoration Shop using coins saved in ProgressionManager.
    /// </summary>
    public class DecorShopUI : MonoBehaviour
    {
        [SerializeField] private List<DecorShopEntry> catalog = new List<DecorShopEntry>();
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text feedbackText;

        private void OnEnable()
        {
            RefreshCoins();
        }

        public void RefreshCoins()
        {
            if (coinsText != null && ProgressionManager.Instance != null)
            {
                coinsText.text = $"{ProgressionManager.Instance.Data.coins}";
            }
        }

        public void BuyDecorByIndex(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.Count) return;
            if (ProgressionManager.Instance == null) return;

            DecorShopEntry entry = catalog[index];
            if (ProgressionManager.Instance.Data.unlockedDecorIds.Contains(entry.decorId))
            {
                bool equipped = ProgressionManager.Instance.ToggleEquipDecor(entry.decorId);
                SetFeedback(equipped ? $"{entry.displayName} equipped!" : $"{entry.displayName} unequipped.");
                return;
            }

            if (ProgressionManager.Instance.TryUnlockDecor(entry.decorId, entry.coinCost))
            {
                ProgressionManager.Instance.ToggleEquipDecor(entry.decorId);
                RefreshCoins();
                SetFeedback($"Unlocked & equipped {entry.displayName}!");
            }
            else
            {
                SetFeedback("Not enough coins yet. Tidy more rooms!");
            }
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
