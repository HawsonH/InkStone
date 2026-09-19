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

namespace InkStone.SceneModules.Warehouse.PlayModeTests
{

public sealed class WarehouseDemoFlowTests
{
    private const string WarehouseScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";
    private const int SceneLoadTimeoutFrames = 600;

    [UnityTest]
    public IEnumerator RawStone_CanBeSelected()
    {
        yield return LoadBootstrapAndWaitForWarehouse();
        var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
        AssertDemoItems(scene);
        yield return SelectAndWaitForLog(scene, "ItemRow-raw-stone-001",
            "Warehouse selected item '端砚原石'. State: RawStone.");
    }

    [UnityTest]
    public IEnumerator WorkInProgressInkstone_CanBeSelected()
    {
        yield return LoadBootstrapAndWaitForWarehouse();
        var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
        AssertDemoItems(scene);
        yield return SelectAndWaitForLog(scene, "ItemRow-in-progress-inkstone-001",
            "Warehouse selected item '云纹端砚半成品'. State: WorkInProgressInkstone.");
    }

    [UnityTest]
    public IEnumerator FinishedInkstone_CanBeSelectedWithScore()
    {
        yield return LoadBootstrapAndWaitForWarehouse();
        var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
        AssertDemoItems(scene);
        yield return SelectAndWaitForLog(scene, "ItemRow-finished-inkstone-001",
            "Warehouse selected item '经典端砚成品'. State: FinishedInkstone. Score: 210.");
    }

    [UnityTest]
    public IEnumerator Return_ProducesCancelledOutcome()
    {
        yield return LoadBootstrapAndWaitForWarehouse();
        var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
        AssertDemoItems(scene);
        yield return ClickAndWaitForLog(FindComponent<Button>(scene, "ReturnButton"),
            "Warehouse completed with outcome 'Cancelled'. No item was selected.");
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

    private static IEnumerator LoadBootstrapAndWaitForWarehouse()
    {
        StartIsolatedDemo<WarehouseDemoInstaller>();

        for (var frame = 0; frame < SceneLoadTimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
            if (scene.IsValid() && scene.isLoaded && FindRows(scene).Length == 3)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail($"Warehouse scene did not load within {SceneLoadTimeoutFrames} frames.");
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

    private static void AssertDemoItems(Scene scene)
    {
        var rows = FindRows(scene);
        Assert.That(rows.Select(row => FindChild<Text>(row, "ItemNameText").text), Is.EqualTo(new[]
        {
            "端砚原石",
            "云纹端砚半成品",
            "经典端砚成品"
        }));
        Assert.That(FindChild<Text>(rows[0], "ItemStateText").text, Is.EqualTo("State: RawStone"));
        Assert.That(FindChild<Text>(rows[1], "ItemStateText").text, Is.EqualTo("State: WorkInProgressInkstone"));
        Assert.That(FindChild<Text>(rows[2], "ItemStateText").text, Is.EqualTo("State: FinishedInkstone"));
        Assert.That(FindChild<Text>(rows[0], "ItemScoreText").gameObject.activeSelf, Is.False);
        Assert.That(FindChild<Text>(rows[1], "ItemScoreText").gameObject.activeSelf, Is.False);
        Assert.That(FindChild<Text>(rows[2], "ItemScoreText").text, Is.EqualTo("Score: 210"));
        Assert.That(FindChild<Text>(rows[2], "ItemScoreText").gameObject.activeSelf, Is.True);
    }

    private static IEnumerator SelectAndWaitForLog(Scene scene, string rowName, string expectedMessage)
    {
        var row = FindRows(scene).Single(candidate => candidate.name == rowName);
        yield return ClickAndWaitForLog(FindChild<Button>(row, "SelectButton"), expectedMessage);
    }

    private static IEnumerator ClickAndWaitForLog(Button button, string expectedMessage)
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
            button.onClick.Invoke();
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
        yield return WaitForWarehouseToUnload();
    }

    private static IEnumerator WaitForWarehouseToUnload()
    {
        for (var frame = 0; frame < SceneLoadTimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(WarehouseScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail($"Warehouse scene did not unload within {SceneLoadTimeoutFrames} frames.");
    }

    private static GameObject[] FindRows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<WarehouseItemRowView>(false))
        .Select(row => row.gameObject)
        .ToArray();

    private static T FindComponent<T>(Scene scene, string objectName) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true))
        .Single(component => component.gameObject.name == objectName);

    private static T FindChild<T>(GameObject parent, string objectName) where T : Component => parent
        .GetComponentsInChildren<T>(true)
        .Single(component => component.gameObject.name == objectName);
}
}