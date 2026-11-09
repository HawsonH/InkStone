#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace InkStone.Editor
{
    /// <summary>Opens the composition root when a new Unity editor session starts.</summary>
    [InitializeOnLoad]
    public static class BootstrapSceneStartup
    {
        private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
        private const string StartupHandledSessionKey = "InkStone.BootstrapSceneStartup.Handled";

        static BootstrapSceneStartup()
        {
            if (SessionState.GetBool(StartupHandledSessionKey, false)) return;

            SessionState.SetBool(StartupHandledSessionKey, true);
            EditorApplication.delayCall += OpenBootstrapScene;
        }

        private static void OpenBootstrapScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().path == BootstrapScenePath) return;

            EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        }
    }
}
#endif
