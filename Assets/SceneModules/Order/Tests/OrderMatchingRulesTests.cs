using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Order.Tests
{
public sealed class OrderMatchingRulesTests
{
    [Test]
    public void IsMatch_RequiresExactRouteAndSufficientScore()
    {
        var order = OrderContractsTests.Offer("order", "route", 10);
        Assert.That(OrderMatchingRules.IsMatch(order, OrderContractsTests.Stone("exact", "route", 10)), Is.True);
        Assert.That(OrderMatchingRules.IsMatch(order, OrderContractsTests.Stone("high", "route", 11)), Is.True);
        Assert.That(OrderMatchingRules.IsMatch(order, OrderContractsTests.Stone("case", "Route", 99)), Is.False);
        Assert.That(OrderMatchingRules.IsMatch(order, OrderContractsTests.Stone("low", "route", 9)), Is.False);
        Assert.Throws<System.ArgumentNullException>(() => OrderMatchingRules.IsMatch(null!, OrderContractsTests.Stone("s", "route", 10)));
        Assert.Throws<System.ArgumentNullException>(() => OrderMatchingRules.IsMatch(order, null!));
    }
}
}