using System;
using System.IO;
using System.Linq;
using InkStone.Bootstrap;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Settlement.Tests
{

public sealed class SettlementArchitectureTests
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string SettlementScenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";

    [Test]
    public void RuntimeAssembly_DoesNotReferenceOtherSceneModules()
    {
        var references = typeof(SettlementCalculator).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.PolishingWaxing")), Is.False);
    }

    [Test]
    public void ContractsAssemblyDefinition_OnlyReferencesGlobalContractsAndHasNoEngineReferences()
    {
        var path = Path.Combine(Application.dataPath, "SceneModules", "Settlement", "Contracts", "InkStone.Settlement.Contracts.asmdef");
        var json = File.ReadAllText(path);

        Assert.That(json, Does.Contain("\"InkStone.Global.Contracts\""));
        Assert.That(json, Does.Contain("\"noEngineReferences\": true"));
        Assert.That(json, Does.Not.Contain("InkStone.Quarry"));
        Assert.That(json, Does.Not.Contain("InkStone.Design"));
        Assert.That(json, Does.Not.Contain("InkStone.Carving"));
        Assert.That(json, Does.Not.Contain("InkStone.PolishingWaxing"));
    }

    [Test]
    public void ProductionSource_DoesNotDirectlyLoadUnloadOrNavigateScenes()
    {
        var moduleDirectory = Path.Combine(Application.dataPath, "SceneModules", "Settlement");
        var sourceFiles = Directory.GetFiles(moduleDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnderTestDirectory(path));

        foreach (var sourceFile in sourceFiles)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.That(source, Does.Not.Contain("SceneManager.LoadScene"), $"Forbidden scene loading API in {sourceFile}.");
            Assert.That(source, Does.Not.Contain("UnloadSceneAsync"), $"Forbidden scene unloading API in {sourceFile}.");
            Assert.That(source, Does.Not.Contain("ISceneNavigator"), $"Forbidden direct navigation dependency in {sourceFile}.");
        }
    }

    [Test]
    public void BuildSettings_PreserveExistingModulesAndContainNoDuplicates()
    {
        var paths = EditorBuildSettings.scenes.Select(scene => scene.path).ToArray();

        Assert.That(paths, Does.Contain(BootstrapScenePath));
        Assert.That(paths, Does.Contain("Assets/SceneModules/Quarry/Scenes/Quarry.unity"));
        Assert.That(paths, Does.Contain("Assets/SceneModules/Design/Scenes/Design.unity"));
        Assert.That(paths, Does.Contain("Assets/SceneModules/Carving/Scenes/Carving.unity"));
        Assert.That(paths, Does.Contain("Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity"));
        Assert.That(paths, Does.Contain(SettlementScenePath));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void BootstrapInstallers_PreserveExistingModulesAndAppendUniqueSettlementInstaller()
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

        var serializedBootstrapper = new SerializedObject(bootstrapper);
        var installers = serializedBootstrapper.FindProperty("_installers");
        var installerObjects = Enumerable.Range(0, installers.arraySize)
            .Select(index => installers.GetArrayElementAtIndex(index).objectReferenceValue)
            .ToArray();

        Assert.That(installerObjects.Count(item => item is SettlementDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects, Has.Length.GreaterThanOrEqualTo(5));
        Assert.That(installerObjects[4], Is.TypeOf<SettlementDemoInstaller>());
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