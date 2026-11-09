using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine.Audio;

namespace InkStone.Feedback.Editor
{
    internal static class MixerAssetAuthoring
    {
        // Unity has no public mixer creation API; reflection is confined to this one-time editor authoring tool.
        public static AudioMixer Ensure(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (existing != null) return existing;
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController")).First(item => item != null);
            var mixer = (AudioMixer)type.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { path });
            var master = type.GetProperty("masterGroup").GetValue(mixer);
            var exposedProperty = type.GetProperty("exposedParameters");
            var parameterType = exposedProperty.PropertyType.GetElementType();
            var parameters = Array.CreateInstance(parameterType, 2);
            var names = new[] { "Music", "Effects" };
            for (var i = 0; i < names.Length; i++)
            {
                var group = type.GetMethod("CreateNewGroup").Invoke(mixer, new object[] { names[i], false });
                type.GetMethod("AddChildToParent").Invoke(mixer, new[] { group, master });
                var parameter = Activator.CreateInstance(parameterType);
                parameterType.GetField("name").SetValue(parameter, names[i] + "Volume");
                parameterType.GetField("guid").SetValue(parameter, group.GetType().GetMethod("GetGUIDForVolume").Invoke(group, null));
                parameters.SetValue(parameter, i);
            }
            exposedProperty.SetValue(mixer, parameters);
            mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }
    }
}
