using UnityEngine;

namespace Core.Services
{
    /// <summary>
    /// Reusable mobile haptic feedback helper.
    /// Respects player's Haptic toggle in Settings.
    /// </summary>
    public static class HapticManager
    {
        public static bool Enabled { get; set; } = true;

        public static void LightImpact()
        {
            if (!Enabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
