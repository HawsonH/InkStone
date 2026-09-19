using System;
using System.IO;
using System.Linq;
using InkStone.Bootstrap;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.PolishingWaxing.Tests
{

public sealed class PolishingWaxingArchitectureTests
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string PolishingWaxingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity";

    [Test]
    public void RuntimeAssembly_DoesNotReferenceOtherSceneModules()
    {
        var references = typeof(PolishingWaxingScoreRules).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
    }

    [Test]
    public void ContractsAssemblyDefinition_OnlyReferencesGlobalContractsAndHasNoEngineReferences()
    {
        var path = Path.Combine(Application.dataPath, "SceneModules", "PolishingWaxing", "Contracts", "InkStone.PolishingWaxing.Contracts.asmdef");
        var json = File.ReadAllText(path);

        Assert.That(json, Does.Contain("\"InkStone.Global.Contracts\""));
        Assert.That(json, Does.Contain("\"noEngineReferences\": true"));
        Assert.That(json, Does.Not.Contain("InkStone.Quarry"));
        Assert.That(json, Does.Not.Contain("InkStone.Design"));
        Assert.That(json, Does.Not.Contain("InkStone.Carving"));
    }

    [Test]
    public void ProductionSource_DoesNotDirectlyLoadOrUnloadScenes()
    {
        var moduleDirectory = Path.Combine(Application.dataPath, "SceneModules", "PolishingWaxing");
        var sourceFiles = Directory.GetFiles(moduleDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnderTestsDirectory(path));

        foreach (var sourceFile in sourceFiles)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.That(source, Does.Not.Contain("SceneManager.LoadScene"), $"Forbidden scene loading API in {sourceFile}.");
            Assert.That(source, Does.Not.Contain("UnloadSceneAsync"), $"Forbidden scene unloading API in {sourceFile}.");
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
        Assert.That(paths, Does.Contain(PolishingWaxingScenePath));
        Assert.That(paths.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
    }

    [Test]
    public void BootstrapInstallers_PreserveExistingModulesAndAppendUniquePolishingWaxingInstaller()
    {
        var scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        var bootstrapper = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Bootstrapper>(true))
            .Single();

        Assert.That(bootstrapper.GetComponents<QuarryDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<DesignDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<CarvingDemoInstaller>(), Has.Length.EqualTo(1));
        Assert.That(bootstrapper.GetComponents<PolishingWaxingDemoInstaller>(), Has.Length.EqualTo(1));

        var serializedBootstrapper = new SerializedObject(bootstrapper);
        var installers = serializedBootstrapper.FindProperty("_installers");
        var installerObjects = Enumerable.Range(0, installers.arraySize)
            .Select(index => installers.GetArrayElementAtIndex(index).objectReferenceValue)
            .ToArray();

        Assert.That(installerObjects.Count(item => item is QuarryDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects.Count(item => item is DesignDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects.Count(item => item is CarvingDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects.Count(item => item is PolishingWaxingDemoInstaller), Is.EqualTo(1));
        Assert.That(installerObjects, Has.Length.GreaterThanOrEqualTo(4));
        Assert.That(installerObjects[3], Is.TypeOf<PolishingWaxingDemoInstaller>());
        Assert.That(installerObjects.Distinct().Count(), Is.EqualTo(installerObjects.Length));
    }

    private static bool IsUnderTestsDirectory(string path)
    {
        var testsSegment = $"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}";
        return path.IndexOf(testsSegment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
}