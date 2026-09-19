using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settlement.PlayModeTests
{

public sealed class SettlementDemoFlowTests
{
    private const string SettlementScenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";
    private const int SceneLoadTimeoutFrames = 600;

    [UnityTest]
    public IEnumerator ConfirmFlow_LoadsDemoScoresAndReturnsTotalScore210()
    {
        yield return LoadBootstrapAndWaitForSettlement();

        var settlementScene = SceneManager.GetSceneByPath(SettlementScenePath);
        AssertDemoScores(settlementScene);

        yield return CompleteFlowAndWaitForLog(
            settlementScene,
            "ConfirmButton",
            "Settlement succeeded. Finished inkstone: '经典端砚'. Total score: 210. " +
            "Persistence remains the caller's responsibility.");
    }

    [UnityTest]
    public IEnumerator CancelFlow_LoadsDemoScoresAndReturnsCancelledResult()
    {
        yield return LoadBootstrapAndWaitForSettlement();

        var settlementScene = SceneManager.GetSceneByPath(SettlementScenePath);
        AssertDemoScores(settlementScene);

        yield return CompleteFlowAndWaitForLog(
            settlementScene,
            "CancelButton",
            "Settlement completed with outcome 'Cancelled'. No finished inkstone was produced.");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (var bootstrapper in Object.FindObjectsByType<Bootstrapper>(FindObjectsSortMode.None))
        {
            Object.Destroy(bootstrapper.gameObject);
        }

        yield return null;
    }

    private static IEnumerator LoadBootstrapAndWaitForSettlement()
    {
        StartIsolatedDemo<SettlementDemoInstaller>();

        for (var frame = 0; frame < SceneLoadTimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(SettlementScenePath);
            if (scene.IsValid() && scene.isLoaded && IsDemoUiReady(scene))
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail($"Settlement scene did not load within {SceneLoadTimeoutFrames} frames.");
    }

    private static void StartIsolatedDemo<TInstaller>() where TInstaller : MonoBehaviour
    {
        var host = new GameObject($"Isolated{typeof(TInstaller).Name}");
        host.SetActive(false);
        var installer = host.AddComponent<TInstaller>();
        var bootstrapper = host.AddComponent<Bootstrapper>();
        typeof(Bootstrapper).GetField("_installers", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(bootstrapper, new List<MonoBehaviour> { installer });
        host.SetActive(true);
    }

    private static bool IsDemoUiReady(Scene scene)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Text>(true))
            .Any(text => text.gameObject.name == "TotalScoreText" && text.text == "Total Score: 210");
    }

    private static IEnumerator WaitForSettlementToUnload()
    {
        for (var frame = 0; frame < SceneLoadTimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(SettlementScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail($"Settlement scene did not unload within {SceneLoadTimeoutFrames} frames.");
    }

    private static IEnumerator CompleteFlowAndWaitForLog(Scene scene, string buttonName, string expectedMessage)
    {
        var receivedExpectedMessage = false;
        void CaptureLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log && condition == expectedMessage)
            {
                receivedExpectedMessage = true;
            }
        }

        Application.logMessageReceived += CaptureLog;
        try
        {
            FindComponent<Button>(scene, buttonName).onClick.Invoke();
            for (var frame = 0; frame < SceneLoadTimeoutFrames && !receivedExpectedMessage; frame++)
            {
                yield return null;
            }
        }
        finally
        {
            Application.logMessageReceived -= CaptureLog;
        }

        Assert.That(receivedExpectedMessage, Is.True, $"Expected runtime log was not emitted: {expectedMessage}");
        yield return WaitForSettlementToUnload();
    }

    private static void AssertDemoScores(Scene settlementScene)
    {
        var breakdown = FindComponent<Text>(settlementScene, "ScoreBreakdownText").text;
        var total = FindComponent<Text>(settlementScene, "TotalScoreText").text;

        Assert.That(breakdown, Does.Contain("Stone Base Score: 10"));
        Assert.That(breakdown, Does.Contain("雕刻: 100"));
        Assert.That(breakdown, Does.Contain("打磨与上蜡: 100"));
        Assert.That(total, Is.EqualTo("Total Score: 210"));
    }

    private static T FindComponent<T>(Scene scene, string objectName)
        where T : Component
    {
        var matches = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .Where(component => component.gameObject.name == objectName)
            .ToArray();

        Assert.That(matches, Has.Length.EqualTo(1),
            $"Expected exactly one '{objectName}' with component {typeof(T).Name} in '{scene.path}'.");
        return matches[0];
    }
}
}