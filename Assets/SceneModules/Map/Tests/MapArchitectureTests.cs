using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Map.Tests
{

public sealed class MapArchitectureTests
{
    private const string BootstrapPath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string MapPath = "Assets/SceneModules/Map/Scenes/Map.unity";
    private static readonly string[] RequiredPaths =
    {
        BootstrapPath,
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
        MapPath
    };

    [Test]
    public void ContractsAssembly_HasOnlyAllowedProjectReferenceAndNoUnityReference()
    {
        var references = typeof(MapRequest).Assembly.GetReferencedAssemblies();
        Assert.That(references.Any(reference => reference.Name!.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Where(reference => reference.Name!.StartsWith("InkStone."))
            .Select(reference => reference.Name), Is.EqualTo(new[] { "InkStone.Global.Contracts" }));
        var asmdef = File.ReadAllText(Path.Combine(Application.dataPath, "SceneModules", "Map", "Contracts", "InkStone.Map.Contracts.asmdef"));
        Assert.That(asmdef, Does.Contain("\"noEngineReferences\": true"));
    }

    [Test]
    public void RuntimeAssembly_DoesNotReferenceOtherModulesOrNavigatorRuntime()
    {
        var references = typeof(MapSceneRoot).Assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
        foreach (var forbidden in new[] { "Quarry", "Design", "Carving", "PolishingWaxing", "Settlement", "Warehouse", "Global.Runtime" })
        {
            Assert.That(references.Any(name => name!.Contains(forbidden)), Is.False, forbidden);
        }
    }

    [Test]
    public void ProductionSource_HasNoPersistenceNavigationOrStaticMutableState()
    {
        var directory = Path.Combine(Application.dataPath, "SceneModules", "Map");
        var files = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}"))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}"))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}Editor{Path.DirectorySeparatorChar}"));
        foreach (var file in files)
        {
            var source = File.ReadAllText(file);
            foreach (var token in new[] { "PlayerPrefs", "System.IO", "DontDestroyOnLoad", "SceneManager", "UnloadSceneAsync", "ISceneNavigator", "NavigateAsync" })
            {
                Assert.That(source, Does.Not.Contain(token), $"Forbidden token '{token}' in {file}.");
            }
        }

        var mutableStaticFields = typeof(MapSceneRoot).Assembly.GetTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(field => !field.IsLiteral && !field.IsInitOnly)
            .ToArray();
        Assert.That(mutableStaticFields, Is.Empty);
    }

    [Test]
    public void SceneRoot_UsesExplicitStartAndContainsNoDemoData()
    {
        var source = File.ReadAllText(Path.Combine(Application.dataPath, "SceneModules", "Map", "Presentation", "MapSceneRoot.cs"));
        Assert.That(source, Does.Contain("void ISceneModule.Start()"));
        foreach (var demoToken in new[] { "duanxi-quarry", "songhua-river", "shezhou-mountain", "端溪采石场", "松花江矿区", "歙州山场" })
        {
            Assert.That(source, Does.Not.Contain(demoToken));
        }
    }

    [Test]
    public void BuildSettings_PreserveMapPrefixAndContainNoDuplicates()
    {
        var paths = EditorBuildSettings.scenes.Select(scene => scene.path).ToArray();
        Assert.That(paths, Has.Length.GreaterThanOrEqualTo(RequiredPaths.Length));
        Assert.That(paths.Take(RequiredPaths.Length), Is.EqualTo(RequiredPaths));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void Bootstrap_PreservesExistingInstallersAndAppendsUniqueMapInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Bootstrapper>(true)).Single();
        Assert.That(bootstrapper.GetComponents<QuarryDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<DesignDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<CarvingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<PolishingWaxingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<SettlementDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<WarehouseDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<MapDemoInstaller>(), Has.Length.EqualTo(1));
        var serialized = new SerializedObject(bootstrapper);
        var installers = serialized.FindProperty("_installers");
        var values = Enumerable.Range(0, installers.arraySize)
            .Select(index => installers.GetArrayElementAtIndex(index).objectReferenceValue).ToArray();
        Assert.That(values, Has.Length.GreaterThanOrEqualTo(7));
        Assert.That(values[6], Is.TypeOf<MapDemoInstaller>());
        Assert.That(values.Count(value => value is MapDemoInstaller), Is.EqualTo(1));
        Assert.That(values.Distinct().Count(), Is.EqualTo(values.Length));
    }
}
}