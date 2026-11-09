using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Runtime;
using Newtonsoft.Json;
using UnityEngine;

namespace InkStone.Persistence.Unity
{
    public sealed class WeChatLocalSaveStorage : ILocalSaveKeyValue
    {
#if UNITY_EDITOR
        private static readonly Dictionary<string, string> EditorValues = new Dictionary<string, string>();
#endif
        public string Read(string key) => Invoke(key, null, false);
        public void Write(string key, string value) => Invoke(key, value, true);

        private static string Invoke(string key, string value, bool write)
        {
#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
            var pointer = write ? InkStoneSaveWrite(key, value) : InkStoneSaveRead(key);
            if (pointer == IntPtr.Zero) throw new SaveException("Mini-game storage bridge did not respond.");
            try
            {
                var json = Marshal.PtrToStringAnsi(pointer);
                var response = JsonConvert.DeserializeObject<Response>(json);
                if (response == null || !response.ok) throw new SaveException("Mini-game local storage failed: " + response?.error);
                return response.value;
            }
            finally { InkStoneSaveFree(pointer); }
#elif UNITY_EDITOR
            if (!write) return EditorValues.TryGetValue(key, out var stored) ? stored : string.Empty;
            EditorValues[key] = value;
            return null;
#else
            throw new PlatformNotSupportedException("WeChat local storage requires the verified WeChat build.");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
        [DllImport("__Internal")] private static extern IntPtr InkStoneSaveRead(string key);
        [DllImport("__Internal")] private static extern IntPtr InkStoneSaveWrite(string key, string value);
        [DllImport("__Internal")] private static extern void InkStoneSaveFree(IntPtr pointer);
        private sealed class Response { public bool ok; public string value; public string error; }
#endif
    }
}
