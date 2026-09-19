using System;
using System.Linq;
using System.Reflection;
using InkStone.SceneModules.Carving.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Carving.Tests
{

public sealed class CarvingContractsTests
{
    [Test]
    public void Request_PreservesItsImmutableProcessSnapshot()
    {
        var process = new CarvingProcessSnapshot(" classic-inkstone ", " 经典端砚 ");

        var request = new CarvingRequest(process);

        Assert.That(request.Process, Is.SameAs(process));
        Assert.That(request.Process.RouteId, Is.EqualTo("classic-inkstone"));
        Assert.That(request.Process.RouteDisplayName, Is.EqualTo("经典端砚"));
        Assert.That(typeof(CarvingProcessSnapshot).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [Test]
    public void ProcessName_IsAlwaysCarving()
    {
        var process = new CarvingProcessSnapshot("classic-inkstone", "经典端砚");

        Assert.That(process.ProcessName, Is.EqualTo("雕刻"));
        Assert.That(CarvingProcessSnapshot.CarvingProcessName, Is.EqualTo("雕刻"));
    }

    [Test]
    public void SceneId_UsesStableCarvingId()
    {
        Assert.That(CarvingSceneId.Value.Value, Is.EqualTo("module.carving"));
    }

    [TestCase(0)]
    [TestCase(50)]
    [TestCase(100)]
    public void SuccessfulResult_ContainsScoreWithinValidRange(int score)
    {
        var result = CarvingResult.Succeeded(score);

        Assert.That(result.Outcome, Is.EqualTo(CarvingOutcome.Succeeded));
        Assert.That(result.Score, Is.EqualTo(score));
    }

    [TestCase(-1)]
    [TestCase(101)]
    public void SuccessfulResult_RejectsScoreOutsideValidRange(int score)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarvingResult.Succeeded(score));
    }

    [Test]
    public void CancelledResult_HasNoValidScore()
    {
        var result = CarvingResult.Cancelled();

        Assert.That(result.Outcome, Is.EqualTo(CarvingOutcome.Cancelled));
        Assert.That(result.Score, Is.Null);
    }

    [Test]
    public void ContractsAssembly_DoesNotReferenceUnityEngineOrOtherSceneModules()
    {
        var references = typeof(CarvingRequest).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
    }
}
}