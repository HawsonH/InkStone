using System.Collections.Generic;
using InkStone.SceneModules.Settlement.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Settlement.Tests
{

public sealed class SettlementCalculatorTests
{
    [Test]
    public void Settle_AddsStoneBaseScoreAndEveryProcessScore()
    {
        var request = new SettlementRequest(
            "classic-inkstone",
            "经典端砚",
            10,
            new[]
            {
                new SettlementProcessScoreSnapshot("雕刻", 100),
                new SettlementProcessScoreSnapshot("打磨与上蜡", 100)
            });

        var finished = SettlementCalculator.Settle(request, "finished-1");

        Assert.That(finished.Id, Is.EqualTo("finished-1"));
        Assert.That(finished.DisplayName, Is.EqualTo("经典端砚"));
        Assert.That(finished.RouteId, Is.EqualTo(request.RouteId));
        Assert.That(finished.StoneBaseScore, Is.EqualTo(10));
        Assert.That(finished.ProcessScores, Is.EqualTo(request.ProcessScores));
        Assert.That(finished.TotalScore, Is.EqualTo(210));
    }

    [Test]
    public void Settle_WithNoProcessScores_ReturnsStoneBaseScore()
    {
        var request = new SettlementRequest(
            "route",
            "Route",
            75,
            new List<SettlementProcessScoreSnapshot>());

        var finished = SettlementCalculator.Settle(request, "finished-2");

        Assert.That(finished.TotalScore, Is.EqualTo(75));
        Assert.That(finished.ProcessScores, Is.Empty);
    }
}
}