using System.Collections;
using System.IO;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Localization;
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
        root.Initialize(context, new SettingsRequest(.75f, .5f, GameLanguage.English));
        ((ISceneModule)root).Start();
        GameObject.Find("MusicVolumeSlider").GetComponent<Slider>().value = .4f;
        GameObject.Find("SoundEffectsVolumeSlider").GetComponent<Slider>().value = .9f;
        GameObject.Find("EnglishLanguageToggle").GetComponent<Toggle>().isOn = true;
        GameObject.Find("SaveButton").GetComponent<Button>().onClick.Invoke();

        yield return new WaitUntil(() => root.Completion.IsCompleted);
        var result = root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
        Assert.That(result.MusicVolume, Is.EqualTo(.4f));
        Assert.That(result.SoundEffectsVolume, Is.EqualTo(.9f));
        Assert.That(result.Language, Is.EqualTo(GameLanguage.English));
    }

    [UnityTest]
    public IEnumerator VisualCapture_ShowsNonOverlappingTextFreeSettingsGroups()
    {
        Screen.SetResolution(1080, 1920, false);
        yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>();
        var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
        root.Initialize(context);
        root.Initialize(context, new SettingsRequest(.75f, .5f, GameLanguage.ChineseSimplified));
        ((ISceneModule)root).Start();
        yield return Capture("Settings.png");
    }

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, System.Exception exception) { }
    }

    private static IEnumerator Capture(string fileName)
    {
        var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/VisualChecks"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        if (File.Exists(path)) File.Delete(path);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var cameraOwner = new GameObject("VisualCaptureCamera", typeof(Camera));
        var camera = cameraOwner.GetComponent<Camera>();
        cameraOwner.transform.position = new Vector3(0f, 0f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.orthographicSize = 9.6f;
        camera.cullingMask = ~0;
        var renderTexture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = renderTexture;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        var canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1080f, 1920f);
        canvasRect.localScale = Vector3.one * .01f;
        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, 1080f, 1920f), 0, 0);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(renderTexture);
        Object.DestroyImmediate(cameraOwner);
        Assert.That(File.Exists(path), Is.True, path);
    }
}
}
