using System;
using System.Linq;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.PolishingWaxing.Tests
{

public sealed class PolishingWaxingContractsTests
{
    [Test]
    public void Request_PreservesItsImmutableProcessSnapshot()
    {
        var process = new PolishingWaxingProcessSnapshot(" classic-inkstone ", " 经典端砚 ");

        var request = new PolishingWaxingRequest(process);

        Assert.That(request.Process, Is.SameAs(process));
        Assert.That(request.Process.RouteId, Is.EqualTo("classic-inkstone"));
        Assert.That(request.Process.RouteDisplayName, Is.EqualTo("经典端砚"));
        Assert.That(typeof(PolishingWaxingProcessSnapshot).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [Test]
    public void ProcessName_IsAlwaysPolishingAndWaxing()
    {
        var process = new PolishingWaxingProcessSnapshot("classic-inkstone", "经典端砚");

        Assert.That(process.ProcessName, Is.EqualTo("打磨与上蜡"));
        Assert.That(PolishingWaxingProcessSnapshot.PolishingWaxingProcessName, Is.EqualTo("打磨与上蜡"));
        Assert.That(typeof(PolishingWaxingProcessSnapshot).GetConstructors().Single().GetParameters().Length, Is.EqualTo(2));
    }

    [Test]
    public void SceneId_UsesStablePolishingWaxingId()
    {
        Assert.That(PolishingWaxingSceneId.Value.Value, Is.EqualTo("module.polishing-waxing"));
    }

    [TestCase(0)]
    [TestCase(50)]
    [TestCase(100)]
    public void SuccessfulResult_ContainsScoreWithinValidRange(int score)
    {
        var result = PolishingWaxingResult.Succeeded(score);

        Assert.That(result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Succeeded));
        Assert.That(result.Score, Is.EqualTo(score));
    }

    [TestCase(-1)]
    [TestCase(101)]
    public void SuccessfulResult_RejectsScoreOutsideValidRange(int score)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PolishingWaxingResult.Succeeded(score));
    }

    [Test]
    public void CancelledResult_HasNoScore()
    {
        var result = PolishingWaxingResult.Cancelled();

        Assert.That(result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Cancelled));
        Assert.That(result.Score, Is.Null);
    }

    [Test]
    public void ContractsAssembly_DoesNotReferenceUnityEngineOrOtherSceneModules()
    {
        var references = typeof(PolishingWaxingRequest).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
    }
}
}