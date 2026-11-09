using System;
using System.IO;
using System.Linq;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map.Tests
{
public sealed class MapArchitectureTests
{
    private const string ScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";

    [Test]
    public void Contracts_HaveNoUnityOrOtherModuleDependencies()
    {
        var references = typeof(MapRequest).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Any(x => x!.StartsWith("Unity", StringComparison.Ordinal)), Is.False);
        Assert.That(references.Where(x => x!.StartsWith("InkStone.")), Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
    }

    [Test]
    public void Runtime_DoesNotOwnNavigationPersistenceOrOtherModules()
    {
        var references = typeof(MapSceneRoot).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToArray();
        Assert.That(references.Any(x => x == "InkStone.Global.Runtime" || x == "InkStone.Bootstrap" ||
            (x!.StartsWith("InkStone.") && x != "InkStone.Global.Contracts" &&
             x != "InkStone.SceneModules.Contracts" && x != "InkStone.Shared" &&
             x != "InkStone.GameContent.Art")), Is.False);
        AssertProductionSourceHasNo("SceneManager", "ISceneNavigator", "NavigateAsync", "PlayerPrefs", "System.IO", "DontDestroyOnLoad");
    }

    [Test]
    public void Scene_HasExactlyOneRootWithExactGenericContract()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MapSceneRoot>(true)).ToArray();
        Assert.That(roots, Has.Length.EqualTo(1));
        Assert.That(typeof(ISceneModule<MapRequest, MapResult>).IsAssignableFrom(roots[0].GetType()), Is.True);
    }

    [Test]
    public void Scene_UsesOneMapPaperAndAnAuthoredAnchorIconMarker()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var papers = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name == "MapPaper")
            .ToArray();
        Assert.That(papers, Has.Length.EqualTo(1));

        var paperImage = papers[0].GetComponent<Image>();
        Assert.That(paperImage, Is.Not.Null);
        Assert.That(paperImage.sprite, Is.Not.Null);
        Assert.That(paperImage.transform.childCount, Is.EqualTo(1));
        Assert.That(paperImage.transform.GetChild(0).name, Is.EqualTo("LocationMarkerContainer"));

        var marker = paperImage.GetComponentInChildren<MapLocationMarkerView>(true);
        Assert.That(marker, Is.Not.Null);
        Assert.That(marker.LocationId, Is.EqualTo("location.duan-quarry"));
        Assert.That(marker.HasAnchorAndIcon, Is.True);
    }

    private static void AssertProductionSourceHasNo(params string[] tokens)
    {
        var root = Path.Combine(Application.dataPath, "SceneModules", "Map");
        foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                     .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}") &&
                                 !x.Contains($"{Path.DirectorySeparatorChar}Editor{Path.DirectorySeparatorChar}")))
            foreach (var token in tokens) Assert.That(File.ReadAllText(file), Does.Not.Contain(token), $"{token} in {file}");
    }
}
}
