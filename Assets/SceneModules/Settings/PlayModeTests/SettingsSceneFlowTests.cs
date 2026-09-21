using System.Collections;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settings.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settings.PlayModeTests
{
public sealed class SettingsSceneFlowTests
{
    private const string ScenePath = "Assets/SceneModules/Settings/Scenes/Settings.unity";

    [UnityTest]
    public IEnumerator Save_UsesBothValuesFromTheRealSettingsScene()
    {
        yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
        var root = Object.FindFirstObjectByType<SettingsSceneRoot>();
        Assert.That(root, Is.Not.Null);

        var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
        root.Initialize(context);
        root.Initialize(context, new SettingsRequest(.75f, .5f));
        ((ISceneModule)root).Start();
        GameObject.Find("MusicVolumeSlider").GetComponent<Slider>().value = .4f;
        GameObject.Find("SoundEffectsVolumeSlider").GetComponent<Slider>().value = .9f;
        GameObject.Find("SaveButton").GetComponent<Button>().onClick.Invoke();

        yield return new WaitUntil(() => root.Completion.IsCompleted);
        var result = root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
        Assert.That(result.MusicVolume, Is.EqualTo(.4f));
        Assert.That(result.SoundEffectsVolume, Is.EqualTo(.9f));
    }

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, System.Exception exception) { }
    }
}
}