using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
public sealed class OrderPoolServiceTests
{
    [Test]
    public void EnsureActiveOrders_MaintainsTwoDistinctDefinitions()
    {
        var orders = new OrderSystem();
        var pool = new OrderPoolService(orders, new[]
        {
            Definition("common", 60, 69), Definition("elegant", 70, 89), Definition("collector", 90, 100)
        });

        pool.EnsureActiveOrders();
        var first = orders.CaptureSnapshot();
        Assert.That(first.Orders, Has.Count.EqualTo(2));
        Assert.That(first.Orders[0].DefinitionId, Is.Not.EqualTo(first.Orders[1].DefinitionId));
        Assert.That(orders.TryCompleteOrder(first.Orders[0].OrderId, Record(first.Orders[0]), out _), Is.True);

        pool.EnsureActiveOrders();
        var replenished = orders.CaptureSnapshot();
        Assert.That(replenished.Orders, Has.Count.EqualTo(2));
        Assert.That(replenished.CompletedRecords, Has.Count.EqualTo(1));
    }

    private static FlowOrderDefinition Definition(string id, int min, int max) => new FlowOrderDefinition(
        id, id, id, new FinishedInkstoneFilter(minimumTotalScore: min, maximumTotalScore: max), 100);
    private static OrderCompletionRecord Record(OrderData order) => new OrderCompletionRecord(
        order.OrderId, order.DefinitionId, "inkstone.one", "raw.one", "design.one",
        InkStone.GameSystems.Warehouse.Contracts.InkstoneQuality.Good, 75, 360, order.Price, System.DateTimeOffset.UtcNow);
}
}
