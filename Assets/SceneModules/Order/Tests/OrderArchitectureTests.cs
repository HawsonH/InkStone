using System;
using System.IO;
using System.Linq;
using InkStone.Bootstrap;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace InkStone.SceneModules.Order.Tests
{
public sealed class OrderArchitectureTests
{
    private const string Bootstrap = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string OrderScene = "Assets/SceneModules/Order/Scenes/Order.unity";

    [Test]
    public void AssemblyBoundaries_AreExact()
    {
        var contracts = typeof(OrderRequest).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(contracts.Any(x => x.StartsWith("UnityEngine")), Is.False);
        Assert.That(contracts.Where(x => x.StartsWith("InkStone.")).ToArray(), Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
        var runtime = typeof(OrderSceneRoot).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(runtime.Any(x => x == "InkStone.Global.Runtime" || x == "InkStone.Bootstrap" || IsOtherModule(x)), Is.False);
    }

    [Test]
    public void ProductionRuntimeAndDemo_ContainNoForbiddenApis()
    {
        var runtimeFiles = Directory.GetFiles(Path.Combine(Application.dataPath, "SceneModules", "Order"), "*.cs", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Editor{Path.DirectorySeparatorChar}") && !x.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}") && !x.Contains($"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}"));
        foreach (var file in runtimeFiles)
        {
            var source = File.ReadAllText(file);
            foreach (var token in new[] { "SceneManager", "NavigateAsync", "ISceneNavigator", "PlayerPrefs", "Application.Quit", "System.IO", "DontDestroyOnLoad", "InkStone.SceneModules.Warehouse", "InkStone.SceneModules.Settlement" })
                Assert.That(source, Does.Not.Contain(token), $"{token} in {file}");
        }
        foreach (var file in new[] { "OrderDemoInstaller.cs", "OrderDemoEntryPoint.cs" }.Select(x => Path.Combine(Application.dataPath, "Bootstrap", "Scripts", x)))
        {
            var source = File.ReadAllText(file);
            foreach (var token in new[] { "SceneManager", "LoadScene", "UnloadSceneAsync", "Application.Quit", "PlayerPrefs", "System.IO", "DontDestroyOnLoad" })
                Assert.That(source, Does.Not.Contain(token), $"{token} in {file}");
        }
    }

    [Test]
    public void SceneRoot_UsesExplicitStartAndContainsNoDemoConstants()
    {
        var source = File.ReadAllText(Path.Combine(Application.dataPath, "SceneModules", "Order", "Presentation", "OrderSceneRoot.cs"));
        Assert.That(source, Does.Contain("void ISceneModule.Start()"));
        Assert.That(source, Does.Not.Match(@"(?m)^\s*(public|private|protected|internal)?\s*void\s+Start\s*\("));
        foreach (var token in new[] { "order-classic-001", "finished-classic-001", "经典端砚委托", "经典端砚成品" }) Assert.That(source, Does.Not.Contain(token));
    }

    [Test]
    public void BuildSettings_PreserveOrderPrefixAndContainNoDuplicates()
    {
        var paths = EditorBuildSettings.scenes.Select(x => x.path).ToArray();
        var requiredPrefix = new[] { Bootstrap, "Assets/SceneModules/Quarry/Scenes/Quarry.unity", "Assets/SceneModules/Design/Scenes/Design.unity", "Assets/SceneModules/Carving/Scenes/Carving.unity", "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity", "Assets/SceneModules/Settlement/Scenes/Settlement.unity", "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity", "Assets/SceneModules/Map/Scenes/Map.unity", "Assets/SceneModules/Home/Scenes/Home.unity", OrderScene };
        Assert.That(paths, Has.Length.GreaterThanOrEqualTo(requiredPrefix.Length));
        Assert.That(paths.Take(requiredPrefix.Length), Is.EqualTo(requiredPrefix));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void Bootstrap_PreservesOrderInstallerPrefix()
    {
        var scene = EditorSceneManager.OpenScene(Bootstrap, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Bootstrapper>(true)).Single();
        var serialized = new SerializedObject(bootstrapper); var property = serialized.FindProperty("_installers");
        var names = Enumerable.Range(0, property.arraySize).Select(i => property.GetArrayElementAtIndex(i).objectReferenceValue.GetType().Name).ToArray();
        var requiredPrefix = new[] { "QuarryDemoInstaller", "DesignDemoInstaller", "CarvingDemoInstaller", "PolishingWaxingDemoInstaller", "SettlementDemoInstaller", "WarehouseDemoInstaller", "MapDemoInstaller", "HomeDemoInstaller", "OrderDemoInstaller" };
        Assert.That(names, Has.Length.GreaterThanOrEqualTo(requiredPrefix.Length));
        Assert.That(names.Take(requiredPrefix.Length), Is.EqualTo(requiredPrefix));
        Assert.That(names.Distinct().Count(), Is.EqualTo(names.Length));
        Assert.That(bootstrapper.GetComponents<OrderDemoInstaller>(), Has.Length.EqualTo(1));
    }

    [Test]
    public void OrderScene_HasUniqueRootAndRequiredInputSystem()
    {
        var scene = EditorSceneManager.OpenScene(OrderScene, OpenSceneMode.Single);
        Assert.That(scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<OrderSceneRoot>(true)).Count(), Is.EqualTo(1));
        Assert.That(scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<EventSystem>(true)).Count(), Is.EqualTo(1));
        Assert.That(scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<InputSystemUIInputModule>(true)).Count(), Is.EqualTo(1));
    }

    private static bool IsOtherModule(string name) => new[] { "Quarry", "Design", "Carving", "PolishingWaxing", "Settlement", "Warehouse", "Map", "Home" }.Any(x => name.StartsWith("InkStone." + x));
}
}