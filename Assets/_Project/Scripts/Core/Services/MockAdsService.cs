using System;
using UnityEngine;

namespace Core.Services
{
    /// <summary>
    /// Fake ad service for testing in the Unity Editor and offline builds.
    /// Grants the reward immediately after logging to the console.
    /// </summary>
    public class MockAdsService : IAdsService
    {
        public bool IsRewardedAdReady() => true;

        public void ShowRewardedAd(Action onRewardEarned, Action onFailedOrSkipped = null)
        {
            Debug.Log("[MockAds] Rewarded ad watched (simulated). Granting reward!");
            onRewardEarned?.Invoke();
        }
    }
}
