using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace InkStone.Feedback.Editor
{
    public static class FeedbackVerification
    {
        public static void CompileAndroidScripts()
        {
            var output = Path.GetFullPath("TestResults/Feedback/AndroidScripts");
            Directory.CreateDirectory(output);
            var result = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings
            {
                target = BuildTarget.Android,
                group = BuildTargetGroup.Android,
                options = ScriptCompilationOptions.None
            }, output);
            if (result.assemblies == null || !result.assemblies.Any(path => Path.GetFileName(path) == "InkStone.Feedback.dll"))
                throw new InvalidOperationException("Android feedback assembly was not compiled.");
            File.WriteAllText("TestResults/Feedback/AndroidCompilation.txt", string.Join("\n", result.assemblies));
            Debug.Log("Android script compilation passed, including native haptic branch. No APK built.");
        }
    }
}
