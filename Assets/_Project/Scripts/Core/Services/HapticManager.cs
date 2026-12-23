using UnityEngine;

namespace Core.Services
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class HapticManager
    {
        public static bool Enabled { get; set; } = true;
        static float lastImpact = -1;

        public static void LightImpact()
        {
            if (!Enabled || Time.realtimeSinceStartup-lastImpact<.085f) return;
            lastImpact=Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            // KEYBOARD_TAP uses the system's short, preference-aware response.
            UnityEngine.Android.AndroidApplication.InvokeOnUIThread(() =>
            {
                using (var window = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow"))
                using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                    view.Call<bool>("performHapticFeedback",3);
            });
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
