using System;
using System.Runtime.InteropServices;

namespace InkStone.Feedback
{
    internal static class WeChatHaptics
    {
        public static void Play(int preset, Func<bool> stillValid)
        {
#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
            if (stillValid()) InkStoneHaptic(preset >= 16 ? 2 : preset == 0 ? 1 : 0);
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
        [DllImport("__Internal")] private static extern void InkStoneHaptic(int strength);
#endif
    }
}
