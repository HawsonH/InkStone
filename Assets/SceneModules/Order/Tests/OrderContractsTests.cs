using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Order.Tests
{

public sealed class OrderContractsTests
{
    [Test]
    public void Values_TrimTextAndExposeOnlyGetterProperties()
    {
        var requirement = new OrderRequirement(" route ", " 路线 ", 10);
        var order = new OrderOfferSnapshot(" order ", " 委托 ", " 描述 ", requirement, 5, " 金币 ");
        var inkstone = new OrderFinishedInkstoneSnapshot(" stone ", " 成品 ", " route ", " 路线 ", 10);
        Assert.That(requirement.RequiredRouteId, Is.EqualTo("route"));
        Assert.That(order.Id, Is.EqualTo("order"));
        Assert.That(order.DisplayName, Is.EqualTo("委托"));
        Assert.That(order.Description, Is.EqualTo("描述"));
        Assert.That(order.RewardCurrencyDisplayName, Is.EqualTo("金币"));
        Assert.That(inkstone.Id, Is.EqualTo("stone"));
        Assert.That(inkstone.DisplayName, Is.EqualTo("成品"));
        Assert.That(inkstone.RouteDisplayName, Is.EqualTo("路线"));
        foreach (var type in new[] { typeof(OrderRequirement), typeof(OrderOfferSnapshot), typeof(OrderFinishedInkstoneSnapshot), typeof(OrderRequest), typeof(OrderResult) })
            Assert.That(type.GetProperties().All(property => !property.CanWrite), Is.True, type.Name);
    }

    [TestCase(null)] [TestCase("")] [TestCase("   ")]
    public void Values_RejectMissingRequiredText(string? invalid)
    {
        Assert.Throws<ArgumentException>(() => new OrderRequirement(invalid!, "route", 0));
        Assert.Throws<ArgumentException>(() => new OrderRequirement("route", invalid!, 0));
        Assert.Throws<ArgumentException>(() => new OrderFinishedInkstoneSnapshot(invalid!, "name", "route", "route", 0));
        Assert.Throws<ArgumentException>(() => new OrderFinishedInkstoneSnapshot("id", invalid!, "route", "route", 0));
        Assert.Throws<ArgumentException>(() => new OrderFinishedInkstoneSnapshot("id", "name", invalid!, "route", 0));
        Assert.Throws<ArgumentException>(() => new OrderFinishedInkstoneSnapshot("id", "name", "route", invalid!, 0));
        var requirement = Requirement();
        Assert.Throws<ArgumentException>(() => new OrderOfferSnapshot(invalid!, "name", "description", requirement, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new OrderOfferSnapshot("id", invalid!, "description", requirement, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new OrderOfferSnapshot("id", "name", invalid!, requirement, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new OrderOfferSnapshot("id", "name", "description", requirement, 1, invalid!));
    }

    [Test]
    public void Values_ValidateNumbersAndRequiredObjects()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderRequirement("r", "r", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderFinishedInkstoneSnapshot("i", "i", "r", "r", -1));
        Assert.Throws<ArgumentNullException>(() => new OrderOfferSnapshot("o", "o", "d", null!, 1, "coin"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderOfferSnapshot("o", "o", "d", Requirement(), 0, "coin"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderOfferSnapshot("o", "o", "d", Requirement(), -1, "coin"));
    }

    [Test]
    public void Request_DefensivelyCopiesBothListsAndAllowsEmptyLists()
    {
        var firstOrder = Offer("one", "route", 10); var secondOrder = Offer("two", "route", 10);
        var firstStone = Stone("one", "route", 10); var secondStone = Stone("two", "route", 10);
        var orders = new List<OrderOfferSnapshot> { firstOrder };
        var stones = new List<OrderFinishedInkstoneSnapshot> { firstStone };
        var request = new OrderRequest(orders, stones);
        orders[0] = secondOrder; orders.Add(secondOrder); stones[0] = secondStone; stones.Add(secondStone);
        Assert.That(request.Orders, Is.EqualTo(new[] { firstOrder }));
        Assert.That(request.AvailableFinishedInkstones, Is.EqualTo(new[] { firstStone }));
        var empty = new OrderRequest(Array.Empty<OrderOfferSnapshot>(), Array.Empty<OrderFinishedInkstoneSnapshot>());
        Assert.That(empty.Orders, Is.Empty); Assert.That(empty.AvailableFinishedInkstones, Is.Empty);
    }

    [Test]
    public void Request_RejectsNullListsAndNullItems()
    {
        Assert.Throws<ArgumentNullException>(() => new OrderRequest(null!, Array.Empty<OrderFinishedInkstoneSnapshot>()));
        Assert.Throws<ArgumentNullException>(() => new OrderRequest(Array.Empty<OrderOfferSnapshot>(), null!));
        Assert.Throws<ArgumentException>(() => new OrderRequest(new OrderOfferSnapshot[] { null! }, Array.Empty<OrderFinishedInkstoneSnapshot>()));
        Assert.Throws<ArgumentException>(() => new OrderRequest(Array.Empty<OrderOfferSnapshot>(), new OrderFinishedInkstoneSnapshot[] { null! }));
    }

    [Test]
    public void Result_RepresentsSuccessAndCancellationAndRejectsMismatch()
    {
        var order = Offer("order", "route", 10); var stone = Stone("stone", "route", 10);
        var succeeded = OrderResult.Succeeded(order, stone); var cancelled = OrderResult.Cancelled();
        Assert.That(succeeded.Outcome, Is.EqualTo(OrderOutcome.Succeeded));
        Assert.That(succeeded.SelectedOrder, Is.SameAs(order)); Assert.That(succeeded.DeliveredInkstone, Is.SameAs(stone));
        Assert.That(succeeded.RewardCurrency, Is.EqualTo(order.RewardCurrency));
        Assert.That(cancelled.Outcome, Is.EqualTo(OrderOutcome.Cancelled)); Assert.That(cancelled.SelectedOrder, Is.Null);
        Assert.That(cancelled.DeliveredInkstone, Is.Null); Assert.That(cancelled.RewardCurrency, Is.Null);
        Assert.Throws<ArgumentException>(() => OrderResult.Succeeded(order, Stone("wrong", "other", 99)));
        Assert.Throws<ArgumentException>(() => OrderResult.Succeeded(order, Stone("low", "route", 9)));
        Assert.Throws<ArgumentNullException>(() => OrderResult.Succeeded(null!, stone));
        Assert.Throws<ArgumentNullException>(() => OrderResult.Succeeded(order, null!));
    }

    [Test]
    public void SceneIdAndOutcome_AreExact()
    {
        Assert.That(OrderSceneId.Value.Value, Is.EqualTo("module.order"));
        Assert.That(Enum.GetNames(typeof(OrderOutcome)), Is.EqualTo(new[] { "Succeeded", "Cancelled" }));
    }

    internal static OrderRequirement Requirement(string route = "route", int minimum = 10) => new(route, route, minimum);
    internal static OrderOfferSnapshot Offer(string id, string route, int minimum) => new(id, id, "description", Requirement(route, minimum), 25, "金币");
    internal static OrderFinishedInkstoneSnapshot Stone(string id, string route, int score) => new(id, id, route, route, score);
}
}