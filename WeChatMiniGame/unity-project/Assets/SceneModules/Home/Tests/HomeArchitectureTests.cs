using System;
using System.IO;
using System.Linq;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Home.Tests
{
public sealed class HomeArchitectureTests
{
    private const string ScenePath = "Assets/SceneModules/Home/Scenes/Home.unity";

    [Test]
    public void Contracts_HaveNoUnityOrOtherModuleDependencies()
    {
        var references = typeof(HomeRequest).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Any(x => x!.StartsWith("Unity", StringComparison.Ordinal)), Is.False);
        Assert.That(references.Where(x => x!.StartsWith("InkStone.", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
    }

    [Test]
    public void Runtime_DoesNotOwnNavigationPersistenceOrOtherModules()
    {
        AssertRuntimeBoundary(typeof(HomeSceneRoot).Assembly.GetReferencedAssemblies().Select(x => x.Name));
        AssertProductionSourceHasNo("Home", "SceneManager", "ISceneNavigator", "NavigateAsync",
            "PlayerPrefs", "System.IO", "DontDestroyOnLoad", "Application.Quit");
    }

    [Test]
    public void Scene_HasExactlyOneRootWithExactGenericContract()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<HomeSceneRoot>(true)).ToArray();
        Assert.That(roots, Has.Length.EqualTo(1));
        Assert.That(typeof(ISceneModule<HomeRequest, HomeResult>).IsAssignableFrom(roots[0].GetType()), Is.True);
    }

    private static void AssertRuntimeBoundary(System.Collections.Generic.IEnumerable<string> references) =>
        Assert.That(references.Any(x => x == "InkStone.Global.Runtime" || x == "InkStone.Bootstrap" ||
            (x!.StartsWith("InkStone.") && x != "InkStone.Global.Contracts" &&
             x != "InkStone.SceneModules.Contracts" && x != "InkStone.Shared")), Is.False);

    private static void AssertProductionSourceHasNo(string module, params string[] tokens)
    {
        var root = Path.Combine(Application.dataPath, "SceneModules", module);
        foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                     .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}Editor{Path.DirectorySeparatorChar}")))
            foreach (var token in tokens) Assert.That(File.ReadAllText(file), Does.Not.Contain(token), $"{token} in {file}");
    }
}
}