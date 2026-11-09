using System;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.GameSystems.Warehouse.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.Warehouse.Tests
{

/// <summary>验证仓库物品所有权、分类、去重和恢复规则。</summary>
public sealed class WarehouseSystemTests
{
    [Test]
    public void AddAndTakeStone_TransfersStoneOwnership()
    {
        var system = new WarehouseSystem();
        var stone = CreateStone("stone-1");

        system.AddStone(stone);
        var taken = system.TryTakeStone("stone-1", out var removed);

        Assert.That(taken, Is.True);
        Assert.That(removed, Is.SameAs(stone));
        Assert.That(system.TryGetStone("stone-1", out _), Is.False);
    }

    [Test]
    public void AddStone_WhenIdAlreadyExists_RejectsDuplicate()
    {
        var system = new WarehouseSystem();
        system.AddStone(CreateStone("stone-1"));

        Assert.That(
            () => system.AddStone(CreateStone("stone-1")),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That(system.CaptureSnapshot().Stones.Count, Is.EqualTo(1));
    }

    [Test]
    public void Warehouse_ManagesThreeBusinessItemCategoriesIndependently()
    {
        var system = new WarehouseSystem();
        var stone = CreateStone("shared-id");
        var inProgress = new InProgressInkstoneData(
            "shared-id",
            stone,
            "design-1",
            ProductionStage.Carving,
            Array.Empty<ProcessScore>());
        var finished = new FinishedInkstoneData(
            "shared-id",
            stone,
            "design-1",
            Array.Empty<ProcessScore>(),
            10);

        system.AddStone(stone);
        system.AddInProgressInkstone(inProgress);
        system.AddFinishedInkstone(finished);

        var snapshot = system.CaptureSnapshot();
        Assert.That(snapshot.Stones.Count, Is.EqualTo(1));
        Assert.That(snapshot.InProgressInkstones.Count, Is.EqualTo(1));
        Assert.That(snapshot.FinishedInkstones.Count, Is.EqualTo(1));
    }

    [Test]
    public void Restore_WhenSnapshotContainsDuplicateId_KeepsOldWarehouseIntact()
    {
        var system = new WarehouseSystem();
        system.AddStone(CreateStone("old-stone"));
        var invalidSnapshot = new WarehouseSnapshot(
            new[] { CreateStone("duplicate"), CreateStone("duplicate") },
            Array.Empty<InProgressInkstoneData>(),
            Array.Empty<FinishedInkstoneData>());

        Assert.That(
            () => system.Restore(invalidSnapshot),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That(system.TryGetStone("old-stone", out _), Is.True);
    }

    [Test]
    public void Changed_IsNotPublishedWhenRequestedItemDoesNotExist()
    {
        var system = new WarehouseSystem();
        var changeCount = 0;
        system.Changed += _ => changeCount++;

        var taken = system.TryTakeFinishedInkstone("missing", out _);

        Assert.That(taken, Is.False);
        Assert.That(changeCount, Is.Zero);
    }

    private static StoneData CreateStone(string id) =>
        new StoneData(id, "shape.round", "material.duan", "grade.normal", 10);
}
}