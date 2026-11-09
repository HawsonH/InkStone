using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
public sealed class OrderPoolServiceTests
{
    [Test]
    public void EnsureActiveOrders_MaintainsThreeDistinctDefinitions()
    {
        var orders = new OrderSystem();
        var pool = new OrderPoolService(orders, new[]
        {
            Definition("common", 60, 69), Definition("elegant", 70, 89), Definition("collector", 90, 100)
        });

        pool.EnsureActiveOrders();
        var first = orders.CaptureSnapshot();
        Assert.That(first.Orders, Has.Count.EqualTo(3));
        Assert.That(first.Orders[0].DefinitionId, Is.Not.EqualTo(first.Orders[1].DefinitionId));
        Assert.That(orders.TryCompleteOrder(first.Orders[0].OrderId, Record(first.Orders[0]), out _), Is.True);

        pool.EnsureActiveOrders();
        var replenished = orders.CaptureSnapshot();
        Assert.That(replenished.Orders, Has.Count.EqualTo(3));
        Assert.That(replenished.CompletedRecords, Has.Count.EqualTo(1));
    }

    [Test]
    public void EnsureActiveOrders_UpgradesOnlyBuiltInFilterAndPreservesIdentityAndReward()
    {
        var orders = new OrderSystem();
        orders.AddOrder(new OrderData("saved.common", new FinishedInkstoneFilter(minimumTotalScore: 60, maximumTotalScore: 69), 345, "order.common"));
        orders.AddOrder(new OrderData("saved.custom", new FinishedInkstoneFilter(minimumTotalScore: 20, maximumTotalScore: 30), 99, "custom"));
        var pool = new OrderPoolService(orders, new[]
        {
            new FlowOrderDefinition("order.common", "Common", "Common", new FinishedInkstoneFilter(minimumTotalScore: 60), 300),
            new FlowOrderDefinition("order.elegant", "Elegant", "Elegant", new FinishedInkstoneFilter(minimumTotalScore: 70), 700),
            new FlowOrderDefinition("order.collector", "Collector", "Collector", new FinishedInkstoneFilter(minimumTotalScore: 90), 1500)
        });
        pool.EnsureActiveOrders();
        pool.EnsureActiveOrders();
        var snapshot = orders.CaptureSnapshot();
        var builtIn = System.Linq.Enumerable.Single(snapshot.Orders, order => order.OrderId == "saved.common");
        var custom = System.Linq.Enumerable.Single(snapshot.Orders, order => order.OrderId == "saved.custom");
        Assert.That(builtIn.Filter.MaximumTotalScore, Is.Null);
        Assert.That(builtIn.Filter.MinimumTotalScore, Is.EqualTo(60));
        Assert.That(builtIn.Price, Is.EqualTo(345));
        Assert.That(custom.Filter.MaximumTotalScore, Is.EqualTo(30));
        Assert.That(snapshot.Orders, Has.Count.EqualTo(3));
    }

    private static FlowOrderDefinition Definition(string id, int min, int max) => new FlowOrderDefinition(
        id, id, id, new FinishedInkstoneFilter(minimumTotalScore: min, maximumTotalScore: max), 100);
    private static OrderCompletionRecord Record(OrderData order) => new OrderCompletionRecord(
        order.OrderId, order.DefinitionId, "inkstone.one", "raw.one", "design.one",
        InkStone.GameSystems.Warehouse.Contracts.InkstoneQuality.Good, 75, 360, order.Price, System.DateTimeOffset.UtcNow);
}
}
