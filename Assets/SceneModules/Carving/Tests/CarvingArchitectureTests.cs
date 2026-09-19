using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace InkStone.SceneModules.Carving.Tests
{

public sealed class CarvingArchitectureTests
{
    [Test]
    public void RuntimeAssembly_DoesNotReferenceDesignOrQuarry()
    {
        var references = typeof(CarvingScoreRules).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
    }

    [Test]
    public void ProductionSource_DoesNotDirectlyLoadOrUnloadScenes()
    {
        var moduleDirectory = Path.Combine(Application.dataPath, "SceneModules", "Carving");
        var sourceFiles = Directory.GetFiles(moduleDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnderTestsDirectory(path));

        foreach (var sourceFile in sourceFiles)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.That(source, Does.Not.Contain("SceneManager.LoadScene"), $"Forbidden scene loading API in {sourceFile}.");
            Assert.That(source, Does.Not.Contain("UnloadSceneAsync"), $"Forbidden scene unloading API in {sourceFile}.");
        }
    }

    private static bool IsUnderTestsDirectory(string path)
    {
        var testsSegment = $"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}";
        return path.IndexOf(testsSegment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
}