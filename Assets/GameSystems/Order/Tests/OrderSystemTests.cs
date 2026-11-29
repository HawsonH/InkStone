using System;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.Order.Tests
{

/// <summary>验证订单增删、匹配查询、事件和恢复规则。</summary>
public sealed class OrderSystemTests
{
    [Test]
    public void AddAndRemoveOrder_ChangesOrderOwnership()
    {
        var system = new OrderSystem();
        var order = CreateOrder("order-1");

        system.AddOrder(order);
        var removed = system.TryRemoveOrder("order-1", out var removedOrder);

        Assert.That(removed, Is.True);
        Assert.That(removedOrder, Is.SameAs(order));
        Assert.That(system.TryGetOrder("order-1", out _), Is.False);
    }

    [Test]
    public void AddOrder_WhenIdAlreadyExists_RejectsDuplicate()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder("order-1"));

        Assert.That(
            () => system.AddOrder(CreateOrder("order-1")),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That(system.CaptureSnapshot().Orders.Count, Is.EqualTo(1));
    }

    [Test]
    public void FindMatchingOrders_WhenSeveralOrdersMatch_ReturnsAllInInsertionOrder()
    {
        var system = new OrderSystem();
        var first = CreateOrder("order-1", minimumScore: 50);
        var nonMatching = CreateOrder("order-2", designId: "design.dragon");
        var second = CreateOrder("order-3", maximumScore: 100);
        system.AddOrder(first);
        system.AddOrder(nonMatching);
        system.AddOrder(second);

        var matches = system.FindMatchingOrders(CreateInkstone(80));

        Assert.That(matches.Count, Is.EqualTo(2));
        Assert.That(matches[0], Is.SameAs(first));
        Assert.That(matches[1], Is.SameAs(second));
    }

    [Test]
    public void FindMatchingOrders_WhenNoOrderMatches_ReturnsEmptyCollection()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder("order-1", minimumScore: 100));

        var matches = system.FindMatchingOrders(CreateInkstone(99));

        Assert.That(matches, Is.Empty);
    }

    [Test]
    public void Restore_ReplacesCurrentOrdersAndPreservesSnapshotOrder()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder("old-order"));
        var first = CreateOrder("new-order-1");
        var second = CreateOrder("new-order-2");

        system.Restore(new OrderSnapshot(new[] { first, second }));

        var snapshot = system.CaptureSnapshot();
        Assert.That(system.TryGetOrder("old-order", out _), Is.False);
        Assert.That(snapshot.Orders[0], Is.SameAs(first));
        Assert.That(snapshot.Orders[1], Is.SameAs(second));
    }

    [Test]
    public void CaptureAndRestore_PreservesPersistableFilterConditions()
    {
        var source = new OrderSystem();
        var order = new OrderData(
            "order-1",
            new FinishedInkstoneFilter(
                shapeId: "shape.round",
                materialId: "material.duan",
                gradeId: "grade.fine",
                designId: "design.cloud",
                minimumTotalScore: 80,
                maximumTotalScore: 100),
            250);
        source.AddOrder(order);

        var restored = new OrderSystem();
        restored.Restore(source.CaptureSnapshot());

        Assert.That(restored.FindMatchingOrders(CreateInkstone(80)), Has.Count.EqualTo(1));
        Assert.That(restored.FindMatchingOrders(CreateInkstone(100)), Has.Count.EqualTo(1));
        Assert.That(restored.FindMatchingOrders(CreateInkstone(79)), Is.Empty);
        Assert.That(restored.TryGetOrder("order-1", out var restoredOrder), Is.True);
        Assert.That(restoredOrder.Price, Is.EqualTo(250));
        Assert.That(restoredOrder.Filter.MaximumTotalScore, Is.EqualTo(100));
    }

    [Test]
    public void Restore_WhenSnapshotContainsDuplicateId_KeepsOldOrdersIntact()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder("old-order"));
        var invalidSnapshot = new OrderSnapshot(
            new[] { CreateOrder("duplicate"), CreateOrder("duplicate") });

        Assert.That(
            () => system.Restore(invalidSnapshot),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That(system.TryGetOrder("old-order", out _), Is.True);
    }

    [Test]
    public void Changed_IsPublishedOnlyWhenStateActuallyChanges()
    {
        var system = new OrderSystem();
        var changeCount = 0;
        system.Changed += _ => changeCount++;
        var order = CreateOrder("order-1");

        system.AddOrder(order);
        var missingRemoved = system.TryRemoveOrder("missing", out _);
        system.Restore(system.CaptureSnapshot());

        Assert.That(missingRemoved, Is.False);
        Assert.That(changeCount, Is.EqualTo(1));
    }

    [Test]
    public void OrderLookups_WhenIdHasSurroundingWhitespace_UseTrimmedId()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder(" order-1 "));

        Assert.That(system.TryGetOrder("  order-1\t", out var found), Is.True);
        Assert.That(found.OrderId, Is.EqualTo("order-1"));
        Assert.That(system.TryRemoveOrder(" order-1", out var removed), Is.True);
        Assert.That(removed, Is.SameAs(found));
        Assert.That(system.TryGetOrder("order-1", out _), Is.False);
    }

    [Test]
    public void TryCompleteOrder_WhenIdHasSurroundingWhitespace_CompletesTheOrder()
    {
        var system = new OrderSystem();
        system.AddOrder(CreateOrder("order-1"));
        var record = new OrderCompletionRecord(
            "order-1", "definition-1", "inkstone-1", "raw-1", "design-1",
            InkstoneQuality.Good, 75, 360, 100, DateTimeOffset.UtcNow);

        var completed = system.TryCompleteOrder(" order-1 ", record, out var order);

        Assert.That(completed, Is.True);
        Assert.That(order.OrderId, Is.EqualTo("order-1"));
        Assert.That(system.TryGetOrder("order-1", out _), Is.False);
        Assert.That(system.CaptureSnapshot().CompletedRecords.Count, Is.EqualTo(1));
    }

    private static OrderData CreateOrder(
        string id,
        string designId = null,
        int? minimumScore = null,
        int? maximumScore = null)
    {
        return new OrderData(
            id,
            new FinishedInkstoneFilter(
                designId: designId,
                minimumTotalScore: minimumScore,
                maximumTotalScore: maximumScore),
            100);
    }

    private static FinishedInkstoneData CreateInkstone(int totalScore)
    {
        var stone = new StoneData(
            "stone-1",
            "shape.round",
            "material.duan",
            "grade.fine",
            10);
        return new FinishedInkstoneData(
            "inkstone-1",
            stone,
            "design.cloud",
            Array.Empty<ProcessScore>(),
            totalScore);
    }
}
}
