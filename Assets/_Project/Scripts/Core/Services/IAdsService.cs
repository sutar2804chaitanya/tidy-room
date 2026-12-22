using System;

namespace Core.Services
{
    public interface IAdsService
    {
        bool IsRewardedAdReady();
        void ShowRewardedAd(Action onRewardEarned, Action onFailedOrSkipped = null);
    }
}
