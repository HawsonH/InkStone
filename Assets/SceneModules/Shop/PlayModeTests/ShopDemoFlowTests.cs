using System.Collections;
using System.Collections.Generic;
using System.Linq;
using InkStone.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop.PlayModeTests
{

public sealed class ShopDemoFlowTests
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string ShopScenePath = "Assets/SceneModules/Shop/Scenes/Shop.unity";
    private const int TimeoutFrames = 600;
    private readonly List<string> _unexpectedErrors = new();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _unexpectedErrors.Clear();
        Application.logMessageReceived += CaptureUnexpectedError;
        yield return LoadBootstrapAndWaitForShop();
    }

    [UnityTest]
    public IEnumerator FinishedInkstoneSale_ReturnsIntentLogsAndUnloads()
    {
        var scene = SceneManager.GetSceneByPath(ShopScenePath);
        Assert.That(FindRows(scene).Select(x => x.name), Is.EqualTo(new[]
        {
            "FinishedInkstoneRow-finished-classic-001", "FinishedInkstoneRow-finished-landscape-001",
            "FinishedInkstoneRow-finished-cloud-001"
        }));
        var classic = FindRow(scene, "FinishedInkstoneRow-finished-classic-001");
        Assert.That(classic.GetComponentsInChildren<Text>(true).Select(x => x.text),
            Does.Contain("Route: 经典端砚").And.Contain("Total Score: 210").And.Contain("Sale Price: 300 金币"));
        classic.SelectButton.onClick.Invoke();
        const string expected = "Shop sale requested. Inkstone: '经典端砚成品'. Sale price: 300 金币. " +
                                "A future ShopSystem, InventorySystem and CurrencySystem will remove the inkstone and apply the currency change.";
        yield return ClickAndWaitForLog(FindComponent<Button>(scene, "ConfirmButton"), expected);
        yield return WaitForShopToUnload();
        Assert.That(_unexpectedErrors, Is.Empty);
    }

    [UnityTest]
    public IEnumerator Return_ReturnsCancelledLogAndUnloads()
    {
        var scene = SceneManager.GetSceneByPath(ShopScenePath);
        const string expected = "Shop completed with outcome 'Cancelled'. No sale was requested and no inventory or currency was changed.";
        yield return ClickAndWaitForLog(FindComponent<Button>(scene, "ReturnButton"), expected);
        yield return WaitForShopToUnload();
        Assert.That(_unexpectedErrors, Is.Empty);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Application.logMessageReceived -= CaptureUnexpectedError;
        foreach (var bootstrapper in Object.FindObjectsByType<Bootstrapper>(FindObjectsSortMode.None))
            Object.Destroy(bootstrapper.gameObject);
        yield return null;
    }

    private void CaptureUnexpectedError(string condition, string stackTrace, LogType type)
    {
        if (type is LogType.Error or LogType.Exception || condition.Contains("NullReferenceException") ||
            condition.Contains("MissingReferenceException") || condition.Contains("error CS"))
            _unexpectedErrors.Add(condition + "\n" + stackTrace);
    }

    private static IEnumerator LoadBootstrapAndWaitForShop()
    {
        var operation = SceneManager.LoadSceneAsync(BootstrapScenePath, LoadSceneMode.Single);
        Assert.That(operation, Is.Not.Null);
        yield return operation;
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(ShopScenePath);
            if (scene.IsValid() && scene.isLoaded && FindRows(scene).Length == 3) yield break;
            yield return null;
        }
        Assert.Fail("Shop scene did not load through Bootstrap and Navigator within the timeout.");
    }

    private static IEnumerator ClickAndWaitForLog(Button button, string expected)
    {
        var received = false;
        void Capture(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log && condition == expected) received = true;
        }
        Application.logMessageReceived += Capture;
        try
        {
            button.onClick.Invoke();
            for (var frame = 0; frame < TimeoutFrames && !received; frame++) yield return null;
        }
        finally
        {
            Application.logMessageReceived -= Capture;
        }
        Assert.That(received, Is.True, $"Expected log was not emitted: {expected}");
    }

    private static IEnumerator WaitForShopToUnload()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(ShopScenePath);
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            yield return null;
        }
        Assert.Fail("Shop scene did not unload within the timeout.");
    }

    private static ShopFinishedInkstoneRowView FindRow(Scene scene, string name) => FindRows(scene).Single(x => x.name == name);
    private static ShopFinishedInkstoneRowView[] FindRows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(x => x.GetComponentsInChildren<ShopFinishedInkstoneRowView>(false)).ToArray();
    private static T FindComponent<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(x => x.GetComponentsInChildren<T>(true)).Single(x => x.gameObject.name == name);
}
}