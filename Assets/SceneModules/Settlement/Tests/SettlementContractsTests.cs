using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Settlement.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Settlement.Tests
{

public sealed class SettlementContractsTests
{
    [Test]
    public void Request_CopiesProcessScoresAndExposesImmutableData()
    {
        var source = new List<SettlementProcessScoreSnapshot>
        {
            new(" 雕刻 ", 90)
        };

        var request = new SettlementRequest(" classic-inkstone ", " 经典端砚 ", 80, source);
        source.Add(new SettlementProcessScoreSnapshot("打磨与上蜡", 100));

        Assert.That(request.RouteId, Is.EqualTo("classic-inkstone"));
        Assert.That(request.RouteDisplayName, Is.EqualTo("经典端砚"));
        Assert.That(request.StoneBaseScore, Is.EqualTo(80));
        Assert.That(request.ProcessScores, Has.Count.EqualTo(1));
        Assert.That(request.ProcessScores[0].ProcessName, Is.EqualTo("雕刻"));
        Assert.That(typeof(SettlementRequest).GetProperties().All(property => !property.CanWrite), Is.True);
        Assert.That(typeof(SettlementProcessScoreSnapshot).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [TestCase(-1)]
    [TestCase(101)]
    public void Scores_RejectValuesOutsideZeroThroughOneHundred(int invalidScore)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SettlementProcessScoreSnapshot("雕刻", invalidScore));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SettlementRequest("route", "Route", invalidScore, Array.Empty<SettlementProcessScoreSnapshot>()));
    }

    [Test]
    public void FinishedInkstone_CopiesScoresAndRequiresMatchingTotal()
    {
        var source = new List<SettlementProcessScoreSnapshot> { new("雕刻", 100) };
        var finished = new FinishedInkstone("inkstone-1", "经典端砚", "classic", "经典端砚", 80, source, 180);
        source.Clear();

        Assert.That(finished.ProcessScores, Has.Count.EqualTo(1));
        Assert.That(finished.TotalScore, Is.EqualTo(180));
        Assert.Throws<ArgumentException>(() =>
            new FinishedInkstone("inkstone-1", "经典端砚", "classic", "经典端砚", 80, finished.ProcessScores, 179));
    }

    [Test]
    public void Result_ExpressesSucceededAndCancelledOutcomes()
    {
        var finished = new FinishedInkstone(
            "inkstone-1",
            "经典端砚",
            "classic",
            "经典端砚",
            80,
            Array.Empty<SettlementProcessScoreSnapshot>(),
            80);

        var succeeded = SettlementResult.Succeeded(finished);
        var cancelled = SettlementResult.Cancelled();

        Assert.That(succeeded.Outcome, Is.EqualTo(SettlementOutcome.Succeeded));
        Assert.That(succeeded.FinishedInkstone, Is.SameAs(finished));
        Assert.That(cancelled.Outcome, Is.EqualTo(SettlementOutcome.Cancelled));
        Assert.That(cancelled.FinishedInkstone, Is.Null);
        Assert.That(Enum.GetNames(typeof(SettlementOutcome)), Is.EqualTo(new[] { "Succeeded", "Cancelled" }));
    }

    [Test]
    public void SceneId_UsesStableSettlementId()
    {
        Assert.That(SettlementSceneId.Value.Value, Is.EqualTo("module.settlement"));
    }

    [Test]
    public void ContractsAssembly_DoesNotReferenceUnityEngineOrOtherSceneModules()
    {
        var references = typeof(SettlementRequest).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.PolishingWaxing")), Is.False);
    }
}
}