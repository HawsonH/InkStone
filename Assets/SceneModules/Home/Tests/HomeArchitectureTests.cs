using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Home.Tests
{

public sealed class HomeArchitectureTests
{
    private const string BootstrapPath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string HomePath = "Assets/SceneModules/Home/Scenes/Home.unity";
    private static readonly string[] RequiredBuildPaths =
    {
        BootstrapPath,
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
        "Assets/SceneModules/Map/Scenes/Map.unity",
        HomePath
    };

    [Test]
    public void ContractsAssembly_OnlyReferencesGlobalContractsAndHasNoEngineReferences()
    {
        var references = typeof(HomeRequest).Assembly.GetReferencedAssemblies();
        Assert.That(references.Any(reference => reference.Name!.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Where(reference => reference.Name!.StartsWith("InkStone."))
            .Select(reference => reference.Name), Is.EqualTo(new[] { "InkStone.Global.Contracts" }));

        var asmdef = File.ReadAllText(Path.Combine(
            Application.dataPath, "SceneModules", "Home", "Contracts", "InkStone.Home.Contracts.asmdef"));
        Assert.That(asmdef, Does.Contain("\"noEngineReferences\": true"));
        foreach (var forbidden in OtherModules())
        {
            Assert.That(asmdef, Does.Not.Contain(forbidden));
        }
    }

    [Test]
    public void RuntimeAssembly_DoesNotReferenceOtherModulesOrGlobalRuntime()
    {
        var references = typeof(HomeSceneRoot).Assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name).ToArray();
        foreach (var forbidden in OtherModules().Concat(new[] { "InkStone.Global.Runtime", "InkStone.Bootstrap" }))
        {
            Assert.That(references, Does.Not.Contain(forbidden));
        }
    }

    [Test]
    public void RuntimeSource_HasNoNavigationExitPersistenceFileIoOrStaticMutableState()
    {
        var homeDirectory = Path.Combine(Application.dataPath, "SceneModules", "Home");
        var runtimeFiles = Directory.GetFiles(homeDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnder(path, "Editor"))
            .Where(path => !IsUnder(path, "Tests"))
            .Where(path => !IsUnder(path, "PlayModeTests"));
        var forbiddenTokens = new[]
        {
            "SceneManager", "UnloadSceneAsync", "ISceneNavigator", "NavigateAsync", "Application.Quit",
            "PlayerPrefs", "System.IO", "File.", "Directory.", "DontDestroyOnLoad"
        };

        foreach (var file in runtimeFiles)
        {
            var source = File.ReadAllText(file);
            foreach (var token in forbiddenTokens)
            {
                Assert.That(source, Does.Not.Contain(token), $"Forbidden token '{token}' in {file}.");
            }
        }

        var mutableStatics = typeof(HomeSceneRoot).Assembly.GetTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(field => !field.IsLiteral && !field.IsInitOnly)
            .ToArray();
        Assert.That(mutableStatics, Is.Empty);
    }

    [Test]
    public void SceneRoot_UsesExplicitStartAndContainsNoDemoDisplayValues()
    {
        var source = File.ReadAllText(Path.Combine(
            Application.dataPath, "SceneModules", "Home", "Presentation", "HomeSceneRoot.cs"));
        Assert.That(source, Does.Contain("void ISceneModule.Start()"));
        Assert.That(source, Does.Not.Contain("从一块原石开始，完成属于你的端砚。"));
        Assert.That(source, Does.Not.Contain("\"InkStone\""));
    }

    [Test]
    public void HomeSceneRootAndInstaller_DoNotInvokeForbiddenApis()
    {
        var rootSource = File.ReadAllText(Path.Combine(
            Application.dataPath, "SceneModules", "Home", "Presentation", "HomeSceneRoot.cs"));
        var installerSource = File.ReadAllText(Path.Combine(
            Application.dataPath, "Bootstrap", "Scripts", "HomeDemoInstaller.cs"));
        foreach (var source in new[] { rootSource, installerSource })
        {
            foreach (var token in new[]
                     {
                         "SceneManager", "NavigateAsync", "Application.Quit", "PlayerPrefs", "System.IO", "File.", "Directory."
                     })
            {
                Assert.That(source, Does.Not.Contain(token));
            }
        }
    }

    [Test]
    public void BuildSettings_PreserveHomePrefixAndContainNoDuplicates()
    {
        var paths = EditorBuildSettings.scenes.Select(scene => scene.path).ToArray();
        Assert.That(paths, Has.Length.GreaterThanOrEqualTo(RequiredBuildPaths.Length));
        Assert.That(paths.Take(RequiredBuildPaths.Length), Is.EqualTo(RequiredBuildPaths));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void Bootstrap_PreservesExistingInstallersAndAppendsUniqueHomeInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Bootstrapper>(true)).Single();

        Assert.That(bootstrapper.GetComponents<QuarryDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<DesignDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<CarvingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<PolishingWaxingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<SettlementDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<WarehouseDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<MapDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<HomeDemoInstaller>(), Has.Length.EqualTo(1));

        var serialized = new SerializedObject(bootstrapper);
        var installers = serialized.FindProperty("_installers");
        var values = Enumerable.Range(0, installers.arraySize)
            .Select(index => installers.GetArrayElementAtIndex(index).objectReferenceValue).ToArray();
        var requiredTypes = new[]
        {
            typeof(QuarryDemoInstaller),
            typeof(DesignDemoInstaller),
            typeof(CarvingDemoInstaller),
            typeof(PolishingWaxingDemoInstaller),
            typeof(SettlementDemoInstaller),
            typeof(WarehouseDemoInstaller),
            typeof(MapDemoInstaller),
            typeof(HomeDemoInstaller)
        };
        Assert.That(values, Has.Length.GreaterThanOrEqualTo(requiredTypes.Length));
        Assert.That(values.Take(requiredTypes.Length).Select(value => value!.GetType()), Is.EqualTo(requiredTypes));
        Assert.That(values.Distinct().Count(), Is.EqualTo(values.Length));
    }

    private static string[] OtherModules() => new[]
    {
        "InkStone.Quarry", "InkStone.Design", "InkStone.Carving", "InkStone.PolishingWaxing",
        "InkStone.Settlement", "InkStone.Warehouse", "InkStone.Map"
    };

    private static bool IsUnder(string path, string directory)
    {
        var segment = $"{Path.DirectorySeparatorChar}{directory}{Path.DirectorySeparatorChar}";
        return path.IndexOf(segment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
}