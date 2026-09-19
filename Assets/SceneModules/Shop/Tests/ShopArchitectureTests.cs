using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
using InkStone.Global.Contracts.Navigation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace InkStone.SceneModules.Shop.Tests
{

public sealed class ShopArchitectureTests
{
    private const string ShopScenePath = "Assets/SceneModules/Shop/Scenes/Shop.unity";
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";

    [Test]
    public void ContractsAssembly_HasOnlyGlobalContractsDependencyAndNoUnityReference()
    {
        var assembly = typeof(Contracts.ShopRequest).Assembly;
        var references = assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Where(x => x != null && x.StartsWith("InkStone.", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
        Assert.That(references.Any(x => x != null && x.StartsWith("Unity", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public void RuntimeAssembly_DoesNotReferenceForbiddenAssemblies()
    {
        var references = typeof(ShopSceneRoot).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references, Does.Not.Contain("InkStone.Global.Runtime"));
        Assert.That(references, Does.Not.Contain("InkStone.Bootstrap"));
        Assert.That(references.Any(x => x != null && x.StartsWith("InkStone.") &&
            x != "InkStone.Global.Contracts" && x != "InkStone.Shop.Contracts"), Is.False);

        var asmdef = File.ReadAllText("Assets/SceneModules/Shop/InkStone.Shop.asmdef");
        StringAssert.Contains("\"InkStone.Global.Contracts\"", asmdef);
        StringAssert.Contains("\"InkStone.Shop.Contracts\"", asmdef);
        StringAssert.Contains("\"Unity.ugui\"", asmdef);
    }

    [Test]
    public void RuntimeSource_HasNoNavigationImplementationOrBusinessSideEffects()
    {
        var source = string.Join("\n", Directory.GetFiles("Assets/SceneModules/Shop/Presentation", "*.cs")
            .Select(File.ReadAllText));
        foreach (var forbidden in new[]
        {
            "SceneManager", "ISceneNavigator", "InkStone.Global.Runtime", "PlayerPrefs", "SaveService",
            "InventorySystem", "CurrencySystem", "Warehouse", "Settlement", "UnityEngine.InputSystem",
            "ShopProduct", "PurchaseRequested", "AvailableCurrency", "Insufficient funds"
        })
            Assert.That(source, Does.Not.Contain(forbidden), forbidden);
    }

    [Test]
    public void SceneRoot_StartIsOnlyAnExplicitInterfaceImplementation()
    {
        var publicStart = typeof(ShopSceneRoot).GetMethod("Start", BindingFlags.Public | BindingFlags.Instance);
        Assert.That(publicStart, Is.Null);
        var map = typeof(ShopSceneRoot).GetInterfaceMap(typeof(ISceneModule));
        var startIndex = Array.FindIndex(map.InterfaceMethods, method => method.Name == nameof(ISceneModule.Start));
        Assert.That(startIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(map.TargetMethods[startIndex].IsPrivate, Is.True);
    }

    [Test]
    public void ShopScene_HasUniqueRootEventSystemAndInputModule()
    {
        var scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        Assert.That(roots.SelectMany(x => x.GetComponentsInChildren<ShopSceneRoot>(true)).Count(), Is.EqualTo(1));
        Assert.That(roots.SelectMany(x => x.GetComponentsInChildren<EventSystem>(true)).Count(), Is.EqualTo(1));
        Assert.That(roots.SelectMany(x => x.GetComponentsInChildren<InputSystemUIInputModule>(true)).Count(), Is.EqualTo(1));
    }

    [Test]
    public void BuildSettings_HaveExpectedExactOrder()
    {
        var expected = new[]
        {
            BootstrapScenePath,
            "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
            "Assets/SceneModules/Design/Scenes/Design.unity",
            "Assets/SceneModules/Carving/Scenes/Carving.unity",
            "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
            "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
            "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
            "Assets/SceneModules/Map/Scenes/Map.unity",
            "Assets/SceneModules/Home/Scenes/Home.unity",
            "Assets/SceneModules/Order/Scenes/Order.unity",
            ShopScenePath
        };
        Assert.That(EditorBuildSettings.scenes.Select(x => x.path), Is.EqualTo(expected));
        Assert.That(EditorBuildSettings.scenes.All(x => x.enabled), Is.True);
    }

    [Test]
    public void Bootstrap_HasPreservedNineInstallersAndOneFinalShopInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Bootstrapper>(true)).Single();
        var serialized = new SerializedObject(bootstrapper);
        var property = serialized.FindProperty("_installers");
        var installers = Enumerable.Range(0, property.arraySize)
            .Select(index => property.GetArrayElementAtIndex(index).objectReferenceValue as MonoBehaviour).ToArray();
        Assert.That(installers.All(x => x != null), Is.True);
        Assert.That(installers.Select(x => x!.GetType().Name), Is.EqualTo(new[]
        {
            "QuarryDemoInstaller", "DesignDemoInstaller", "CarvingDemoInstaller", "PolishingWaxingDemoInstaller",
            "SettlementDemoInstaller", "WarehouseDemoInstaller", "MapDemoInstaller", "HomeDemoInstaller",
            "OrderDemoInstaller", "ShopDemoInstaller"
        }));
        Assert.That(bootstrapper.GetComponents<ShopDemoInstaller>(), Has.Length.EqualTo(1));
    }

    [Test]
    public void BootstrapBuilder_ContainsNoLegacyInstallerTypeHandling()
    {
        var source = File.ReadAllText("Assets/Bootstrap/Editor/ShopBootstrapAssetBuilder.cs");
        foreach (var legacy in new[]
        {
            "QuarryDemoInstaller", "DesignDemoInstaller", "CarvingDemoInstaller", "PolishingWaxingDemoInstaller",
            "SettlementDemoInstaller", "WarehouseDemoInstaller", "MapDemoInstaller", "HomeDemoInstaller",
            "OrderDemoInstaller"
        })
            Assert.That(source, Does.Not.Contain(legacy));
    }
}
}