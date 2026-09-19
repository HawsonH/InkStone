using System;
using System.IO;
using System.Linq;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Warehouse.Tests
{
public sealed class WarehouseArchitectureTests
{
    private const string ScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    [Test]
    public void Contracts_HaveNoUnityOrOtherModuleDependencies()
    {
        var references = typeof(WarehouseRequest).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Any(x => x!.StartsWith("Unity", StringComparison.Ordinal)), Is.False);
        Assert.That(references.Where(x => x!.StartsWith("InkStone.")), Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
    }

    [Test]
    public void Runtime_DoesNotOwnNavigationPersistenceOrOtherModules()
    {
        var references = typeof(WarehouseSceneRoot).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Any(x => x == "InkStone.Global.Runtime" || x == "InkStone.Bootstrap" ||
            (x!.StartsWith("InkStone.") && x != "InkStone.Global.Contracts" &&
             x != "InkStone.SceneModules.Contracts")), Is.False);
        AssertProductionSourceHasNo("SceneManager", "ISceneNavigator", "NavigateAsync", "PlayerPrefs", "System.IO", "DontDestroyOnLoad");
    }

    [Test]
    public void Scene_HasExactlyOneRootWithExactGenericContract()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<WarehouseSceneRoot>(true)).ToArray();
        Assert.That(roots, Has.Length.EqualTo(1));
        Assert.That(typeof(ISceneModule<WarehouseRequest, WarehouseResult>).IsAssignableFrom(roots[0].GetType()), Is.True);
    }

    private static void AssertProductionSourceHasNo(params string[] tokens)
    {
        var root = Path.Combine(Application.dataPath, "SceneModules", "Warehouse");
        foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                     .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}Editor{Path.DirectorySeparatorChar}")))
            foreach (var token in tokens) Assert.That(File.ReadAllText(file), Does.Not.Contain(token), $"{token} in {file}");
    }
}
}