using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse.PlayModeTests
{

public sealed class WarehouseDemoFlowTests
{
    private const string WarehousePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator FirstItem_ReturnsStableIdentityAndUnloads() => SelectItem(0);

    [UnityTest]
    public IEnumerator SecondItem_ReturnsStableIdentityAndUnloads() => SelectItem(1);

    [UnityTest]
    public IEnumerator ThirdItem_ReturnsStableIdentityAndUnloads() => SelectItem(2);

    private static IEnumerator SelectItem(int index)
    {
        var items = CreateItems();
        var navigation = Navigate(new WarehouseRequest(items));
        yield return WaitForRows(3);

        Rows(SceneManager.GetSceneByPath(WarehousePath))[index].SelectButton.onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(WarehouseOutcome.ItemSelected));
        Assert.That(navigation.Result.ItemId, Is.EqualTo(items[index].ItemId));
        Assert.That(navigation.Result.Kind, Is.EqualTo(items[index].Kind));
        AssertSceneUnloaded();
    }

    [UnityTest]
    public IEnumerator Return_ReturnsCancelledAndUnloads()
    {
        var navigation = Navigate(new WarehouseRequest(CreateItems()));
        yield return WaitForRows(3);
        Find<Button>(SceneManager.GetSceneByPath(WarehousePath), "ReturnButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(WarehouseOutcome.Cancelled));
        Assert.That(navigation.Result.ItemId, Is.Null);
        Assert.That(navigation.Result.Kind, Is.Null);
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(WarehousePath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static WarehouseItemSnapshot[] CreateItems() => new[]
    {
        new WarehouseItemSnapshot("raw-stone-001", "端砚原石", WarehouseItemKind.Stone, null, null),
        new WarehouseItemSnapshot("in-progress-inkstone-001", "云纹端砚半成品",
            WarehouseItemKind.InProgressInkstone,
            InkStone.SceneModules.Contracts.Common.ProductionStep.Carving, null),
        new WarehouseItemSnapshot("finished-inkstone-001", "经典端砚成品",
            WarehouseItemKind.FinishedInkstone, null, 210)
    };

    private static Task<WarehouseResult> Navigate(WarehouseRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(WarehouseSceneId.Value, WarehousePath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<WarehouseRequest, WarehouseResult>(WarehouseSceneId.Value, request);
    }

    private static IEnumerator WaitForRows(int count)
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(WarehousePath);
            if (scene.IsValid() && scene.isLoaded && Rows(scene).Length == count) yield break;
            yield return null;
        }
        Assert.Fail("Warehouse scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(WarehousePath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static WarehouseItemRowView[] Rows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<WarehouseItemRowView>(false)).ToArray();

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single(component => component.name == name);
}
}