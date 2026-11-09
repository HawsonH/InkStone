using System;
using UnityEngine;

namespace InkStone.Feedback
{
    public static class AndroidHaptics
    {
        public static void Play(int preset, Func<bool> stillValid)
        {
#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
            WeChatHaptics.Play(preset, stillValid);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    if (!stillValid()) return;
                    try
                    {
                        using var callbackPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                        using var callbackActivity = callbackPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                        using var version = new AndroidJavaClass("android.os.Build$VERSION");
                        var supportedPreset = preset >= 16 && version.GetStatic<int>("SDK_INT") < 30 ? 0 : preset;
                        using var window = callbackActivity.Call<AndroidJavaObject>("getWindow");
                        using var view = window.Call<AndroidJavaObject>("getDecorView");
                        // No IGNORE flags: both system haptic settings and the view setting are respected.
                        view.Call<bool>("performHapticFeedback", supportedPreset);
                    }
                    catch (AndroidJavaException) { }
                }));
            }
            catch (AndroidJavaException) { }
#endif
        }
    }
}
