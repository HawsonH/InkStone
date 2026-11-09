using System;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.Order.Tests
{
public sealed class OrderCompletionRecordTests
{
    [Test]
    public void TryCompleteOrder_RemovesOfferAndRetainsNewestFiftyRecords()
    {
        var system = new OrderSystem();
        for (var index = 0; index < 51; index++)
        {
            var id = "order." + index;
            system.AddOrder(new OrderData(id, new FinishedInkstoneFilter(), 100, "definition." + index));
            Assert.That(system.TryCompleteOrder(id, CreateRecord(id, index), out _), Is.True);
        }

        var snapshot = system.CaptureSnapshot();
        Assert.That(snapshot.Orders, Is.Empty);
        Assert.That(snapshot.CompletedRecords, Has.Count.EqualTo(50));
        Assert.That(snapshot.CompletedRecords[0].OrderId, Is.EqualTo("order.50"));
        Assert.That(snapshot.CompletedRecords[49].OrderId, Is.EqualTo("order.1"));
    }

    [Test]
    public void TryCompleteOrder_WithUnrelatedRecord_RejectsWithoutMutation()
    {
        var system = new OrderSystem();
        system.AddOrder(new OrderData("order.one", new FinishedInkstoneFilter(), 100, "definition.one"));

        Assert.That(() => system.TryCompleteOrder("order.one", CreateRecord("order.other", 1), out _), Throws.ArgumentException);
        Assert.That(system.CaptureSnapshot().Orders, Has.Count.EqualTo(1));
        Assert.That(system.CaptureSnapshot().CompletedRecords, Is.Empty);
    }

    private static OrderCompletionRecord CreateRecord(string id, int index) => new OrderCompletionRecord(
        id, "definition." + index, "inkstone." + index, "raw." + index, "design." + index,
        InkstoneQuality.Good, 75, 360, 100, DateTimeOffset.UtcNow.AddMinutes(index));
}
}
