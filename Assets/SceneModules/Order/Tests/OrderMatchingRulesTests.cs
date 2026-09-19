using System;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Order.Tests
{
public sealed class OrderMatchingRulesTests
{
    [Test]
    public void IsMatch_RequiresExactRouteAndSufficientScore()
    {
        var order = Offer("order", "route", 10);
        Assert.That(OrderMatchingRules.IsMatch(order, Stone("exact", "route", 10)), Is.True);
        Assert.That(OrderMatchingRules.IsMatch(order, Stone("high", "route", 11)), Is.True);
        Assert.That(OrderMatchingRules.IsMatch(order, Stone("case", "Route", 99)), Is.False);
        Assert.That(OrderMatchingRules.IsMatch(order, Stone("low", "route", 9)), Is.False);
        Assert.Throws<ArgumentNullException>(() => OrderMatchingRules.IsMatch(null!, Stone("s", "route", 10)));
        Assert.Throws<ArgumentNullException>(() => OrderMatchingRules.IsMatch(order, null!));
    }

    private static OrderOfferSnapshot Offer(string id, string designId, int minimumScore) => new(
        id,
        id,
        "测试订单",
        new OrderRequirementSnapshot(
            designId: designId,
            designDisplayName: designId,
            minimumTotalScore: minimumScore),
        100);

    private static FinishedInkstoneSnapshot Stone(string id, string designId, int score) => new(
        id,
        id,
        new StoneSnapshot(
            "stone-source", "测试原石", "shape.rectangle", "长方形",
            "material.duan", "端石", "grade.common", "普通", 10),
        designId,
        designId,
        Array.Empty<ProcessScoreSnapshot>(),
        score);
}
}