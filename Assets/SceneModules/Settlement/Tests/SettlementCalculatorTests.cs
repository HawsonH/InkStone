using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Settlement.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Settlement.Tests
{
public sealed class SettlementCalculatorTests
{
    [Test]
    public void CalculateTotal_AddsStoneBaseScoreAndEveryProcessScore()
    {
        var request = Request(
            10,
            new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 30),
            new ProcessScoreSnapshot(ProductionStep.Polishing, "打磨", 40),
            new ProcessScoreSnapshot(ProductionStep.Waxing, "上蜡", 20));

        Assert.That(SettlementCalculator.CalculateTotal(request), Is.EqualTo(100));
    }

    [Test]
    public void CalculateTotal_WithNoProcessScores_ReturnsStoneBaseScore()
    {
        Assert.That(SettlementCalculator.CalculateTotal(Request(75)), Is.EqualTo(75));
    }

    private static SettlementRequest Request(int baseScore, params ProcessScoreSnapshot[] scores) => new(
        "production-1",
        new StoneSnapshot(
            "stone-1", "测试原石", "shape.rectangle", "长方形",
            "material.duan", "端石", "grade.common", "普通", baseScore),
        "design.classic",
        "经典端砚",
        scores,
        baseScore + Sum(scores));

    private static int Sum(ProcessScoreSnapshot[] scores)
    {
        var total = 0;
        foreach (var score in scores) total += score.Score;
        return total;
    }
}
}