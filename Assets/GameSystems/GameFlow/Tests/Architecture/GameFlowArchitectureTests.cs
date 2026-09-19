using System;
using System.Linq;
using InkStone.Bootstrap;
using InkStone.GameSystems.GameFlow.Unity;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving;
using InkStone.SceneModules.Carving.Contracts;
using InkStone.SceneModules.Design;
using InkStone.SceneModules.Design.Contracts;
using InkStone.SceneModules.Home;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Order;
using InkStone.SceneModules.Order.Contracts;
using InkStone.SceneModules.PolishingWaxing;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.Quarry;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Settlement;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Shop;
using InkStone.SceneModules.Shop.Contracts;
using InkStone.SceneModules.Warehouse;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace InkStone.GameSystems.GameFlow.ArchitectureTests
{
public sealed class GameFlowArchitectureTests
{
    private const string BootstrapPath = "Assets/Bootstrap/Scenes/Bootstrap.unity";

    private static readonly string[] RequiredScenePaths =
    {
        BootstrapPath,
        "Assets/SceneModules/Home/Scenes/Home.unity",
        "Assets/SceneModules/Map/Scenes/Map.unity",
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Order/Scenes/Order.unity",
        "Assets/SceneModules/Shop/Scenes/Shop.unity"
    };

    [Test]
    public void Bootstrap_HasOneConfiguredGameFlowInstallerAsItsOnlyInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Bootstrapper>(true))
            .Single();
        var gameFlowInstaller = bootstrapper.GetComponents<GameFlowInstaller>().Single();
        var serializedBootstrapper = new SerializedObject(bootstrapper);
        var installers = serializedBootstrapper.FindProperty("_installers");

        Assert.That(installers.arraySize, Is.EqualTo(1));
        Assert.That(installers.GetArrayElementAtIndex(0).objectReferenceValue,
            Is.SameAs(gameFlowInstaller));

        var serializedInstaller = new SerializedObject(gameFlowInstaller);
        Assert.That(serializedInstaller.FindProperty("_locations").arraySize, Is.GreaterThan(0));
        Assert.That(serializedInstaller.FindProperty("_designs").arraySize, Is.GreaterThan(0));
        Assert.That(serializedInstaller.FindProperty("_maximumStamina").intValue, Is.GreaterThan(0));
        Assert.That(serializedInstaller.FindProperty("_autoSaveIntervalSeconds").floatValue,
            Is.GreaterThan(0f));

        var scenes = serializedInstaller.FindProperty("_scenes");
        foreach (var propertyName in new[]
                 {
                     "Home", "Map", "Quarry", "Warehouse", "Design", "Carving",
                     "PolishingWaxing", "Settlement", "Order", "Shop"
                 })
        {
            Assert.That(scenes.FindPropertyRelative(propertyName).stringValue,
                Is.Not.Null.And.Not.Empty, propertyName);
        }
    }

    [Test]
    public void BuildSettings_ContainExactlyTheEnabledGameFlowScenesWithBootstrapFirst()
    {
        var scenes = EditorBuildSettings.scenes;
        Assert.That(scenes.Select(scene => scene.path), Is.EqualTo(RequiredScenePaths));
        Assert.That(scenes.All(scene => scene.enabled), Is.True);
        Assert.That(scenes.Select(scene => scene.path)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(scenes.Length));
    }

    [Test]
    public void SceneRoots_UseTheSameCentralContractTypesAsTheGateway()
    {
        AssertExactContract<HomeSceneRoot, HomeRequest, HomeResult>();
        AssertExactContract<MapSceneRoot, MapRequest, MapResult>();
        AssertExactContract<QuarrySceneRoot, QuarryRequest, QuarryResult>();
        AssertExactContract<WarehouseSceneRoot, WarehouseRequest, WarehouseResult>();
        AssertExactContract<DesignSceneRoot, DesignRequest, DesignResult>();
        AssertExactContract<CarvingSceneRoot, CarvingRequest, CarvingResult>();
        AssertExactContract<PolishingWaxingSceneRoot, PolishingWaxingRequest, PolishingWaxingResult>();
        AssertExactContract<SettlementSceneRoot, SettlementRequest, SettlementResult>();
        AssertExactContract<OrderSceneRoot, OrderRequest, OrderResult>();
        AssertExactContract<ShopSceneRoot, ShopRequest, ShopResult>();
    }

    private static void AssertExactContract<TRoot, TRequest, TResult>()
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        var expected = typeof(ISceneModule<TRequest, TResult>);
        Assert.That(expected.IsAssignableFrom(typeof(TRoot)), Is.True,
            $"{typeof(TRoot).FullName} must implement {expected} using the central contract types.");
        Assert.That(typeof(TRequest).Assembly.GetName().Name,
            Is.EqualTo("InkStone.SceneModules.Contracts"));
        Assert.That(typeof(TResult).Assembly.GetName().Name,
            Is.EqualTo("InkStone.SceneModules.Contracts"));
    }
}
}