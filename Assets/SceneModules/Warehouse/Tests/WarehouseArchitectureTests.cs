using System;
using System.IO;
using System.Linq;
using InkStone.Bootstrap;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Warehouse.Tests
{

public sealed class WarehouseArchitectureTests
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string WarehouseScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    [Test]
    public void RuntimeAssembly_DoesNotReferenceOtherSceneModules()
    {
        var references = typeof(WarehouseSceneRoot).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.PolishingWaxing")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Settlement")), Is.False);
    }

    [Test]
    public void ContractsAssemblyDefinition_OnlyReferencesGlobalContractsAndHasNoEngineReferences()
    {
        var path = Path.Combine(Application.dataPath, "SceneModules", "Warehouse", "Contracts", "InkStone.Warehouse.Contracts.asmdef");
        var json = File.ReadAllText(path);

        Assert.That(json, Does.Contain("\"InkStone.Global.Contracts\""));
        Assert.That(json, Does.Contain("\"noEngineReferences\": true"));
        Assert.That(json, Does.Not.Contain("InkStone.Settlement"));
    }

    [Test]
    public void ProductionSource_DoesNotPersistUseGlobalStateOrNavigateScenes()
    {
        var moduleDirectory = Path.Combine(Application.dataPath, "SceneModules", "Warehouse");
        var sourceFiles = Directory.GetFiles(moduleDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnderTestDirectory(path));
        var forbiddenTokens = new[]
        {
            "PlayerPrefs",
            "DontDestroyOnLoad",
            "System.IO",
            "SceneManager.LoadScene",
            "UnloadSceneAsync",
            "ISceneNavigator",
            "InkStone.SceneModules.Settlement"
        };

        foreach (var sourceFile in sourceFiles)
        {
            if (sourceFile.EndsWith("WarehouseSceneAssetBuilder.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var source = File.ReadAllText(sourceFile);
            foreach (var token in forbiddenTokens)
            {
                Assert.That(source, Does.Not.Contain(token), $"Forbidden token '{token}' in {sourceFile}.");
            }
        }
    }

    [Test]
    public void BuildSettings_PreserveExistingModulesAndContainWarehouseWithoutDuplicates()
    {
        var paths = EditorBuildSettings.scenes.Select(scene => scene.path).ToArray();

        var requiredPrefix = new[]
        {
            BootstrapScenePath,
            "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
            "Assets/SceneModules/Design/Scenes/Design.unity",
            "Assets/SceneModules/Carving/Scenes/Carving.unity",
            "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
            "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
            WarehouseScenePath
        };
        Assert.That(paths, Has.Length.GreaterThanOrEqualTo(requiredPrefix.Length));
        Assert.That(paths.Take(requiredPrefix.Length), Is.EqualTo(requiredPrefix));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void SceneRoot_DoesNotContainDemoItemConstantsAndKeepsExplicitModuleStart()
    {
        var path = Path.Combine(Application.dataPath, "SceneModules", "Warehouse", "Presentation", "WarehouseSceneRoot.cs");
        var source = File.ReadAllText(path);

        Assert.That(source, Does.Not.Contain("raw-stone-001"));
        Assert.That(source, Does.Not.Contain("in-progress-inkstone-001"));
        Assert.That(source, Does.Not.Contain("finished-inkstone-001"));
        Assert.That(source, Does.Not.Contain("端砚原石"));
        Assert.That(source, Does.Contain("void ISceneModule.Start()"));
    }

    [Test]
    public void BootstrapInstallers_PreserveExistingModulesAndAppendUniqueWarehouseInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Bootstrapper>(true))
            .Single();

        Assert.That(bootstrapper.GetComponents<QuarryDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<DesignDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<CarvingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<PolishingWaxingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<SettlementDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<WarehouseDemoInstaller>(), Has.Length.EqualTo(1));

        var serializedBootstrapper = new SerializedObject(bootstrapper);
        var installers = serializedBootstrapper.FindProperty("_installers");
        var installerObjects = Enumerable.Range(0, installers.arraySize)
            .Select(index => installers.GetArrayElementAtIndex(index).objectReferenceValue)
            .ToArray();

        Assert.That(installerObjects.Count(item => item is WarehouseDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects, Has.Length.GreaterThanOrEqualTo(6));
        Assert.That(installerObjects[5], Is.TypeOf<WarehouseDemoInstaller>());
        Assert.That(installerObjects.Distinct().Count(), Is.EqualTo(installerObjects.Length));
    }

    private static bool IsUnderTestDirectory(string path)
    {
        var testsSegment = $"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}";
        var playModeTestsSegment = $"{Path.DirectorySeparatorChar}PlayModeTests{Path.DirectorySeparatorChar}";
        return path.IndexOf(testsSegment, StringComparison.OrdinalIgnoreCase) >= 0 ||
               path.IndexOf(playModeTestsSegment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
}