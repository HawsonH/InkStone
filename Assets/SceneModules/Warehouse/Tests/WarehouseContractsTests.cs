using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Warehouse.Tests
{

public sealed class WarehouseContractsTests
{
    [Test]
    public void Snapshot_TrimsValuesAndExposesImmutableData()
    {
        var item = new WarehouseItemSnapshot(" item-1 ", " 经典端砚 ", WarehouseItemState.FinishedInkstone, 210);

        Assert.That(item.Id, Is.EqualTo("item-1"));
        Assert.That(item.DisplayName, Is.EqualTo("经典端砚"));
        Assert.That(item.State, Is.EqualTo(WarehouseItemState.FinishedInkstone));
        Assert.That(item.Score, Is.EqualTo(210));
        Assert.That(typeof(WarehouseItemSnapshot).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Snapshot_RejectsMissingRequiredText(string? invalidValue)
    {
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot(invalidValue!, "name", WarehouseItemState.RawStone, null));
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot("id", invalidValue!, WarehouseItemState.RawStone, null));
    }

    [Test]
    public void Snapshot_EnforcesStateAndScoreInvariants()
    {
        Assert.DoesNotThrow(() => new WarehouseItemSnapshot("raw", "原石", WarehouseItemState.RawStone, null));
        Assert.DoesNotThrow(() => new WarehouseItemSnapshot("work", "半成品", WarehouseItemState.WorkInProgressInkstone, null));
        Assert.DoesNotThrow(() => new WarehouseItemSnapshot("done", "成品", WarehouseItemState.FinishedInkstone, 0));
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot("raw", "原石", WarehouseItemState.RawStone, 1));
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot("work", "半成品", WarehouseItemState.WorkInProgressInkstone, 1));
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot("done", "成品", WarehouseItemState.FinishedInkstone, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarehouseItemSnapshot("done", "成品", WarehouseItemState.FinishedInkstone, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarehouseItemSnapshot("unknown", "未知", (WarehouseItemState)999, null));
    }

    [Test]
    public void Request_DefensivelyCopiesItemsAndAllowsEmptyList()
    {
        var first = Raw("first");
        var second = Raw("second");
        var source = new List<WarehouseItemSnapshot> { first };
        var request = new WarehouseRequest(source);

        source[0] = second;
        source.Add(second);

        Assert.That(request.Items, Has.Count.EqualTo(1));
        Assert.That(request.Items[0], Is.SameAs(first));
        Assert.That(new WarehouseRequest(Array.Empty<WarehouseItemSnapshot>()).Items, Is.Empty);
        Assert.That(typeof(WarehouseRequest).GetProperties().All(property => !property.CanWrite), Is.True);
        Assert.Throws<ArgumentNullException>(() => new WarehouseRequest(null!));
        Assert.Throws<ArgumentException>(() => new WarehouseRequest(new WarehouseItemSnapshot[] { null! }));
    }

    [Test]
    public void Result_ExpressesSelectionAndCancellation()
    {
        var item = Raw("item-1");
        var selected = WarehouseResult.Selected(item);
        var cancelled = WarehouseResult.Cancelled();

        Assert.That(selected.Outcome, Is.EqualTo(WarehouseOutcome.Selected));
        Assert.That(selected.SelectedItem, Is.SameAs(item));
        Assert.That(cancelled.Outcome, Is.EqualTo(WarehouseOutcome.Cancelled));
        Assert.That(cancelled.SelectedItem, Is.Null);
        Assert.Throws<ArgumentNullException>(() => WarehouseResult.Selected(null!));
        Assert.That(Enum.GetNames(typeof(WarehouseOutcome)), Is.EqualTo(new[] { "Selected", "Cancelled" }));
    }

    [Test]
    public void SelectionRules_OnlyAcceptItemsFromTheRequest()
    {
        var item = Raw("inside");
        var request = new WarehouseRequest(new[] { item });

        Assert.DoesNotThrow(() => WarehouseSelectionRules.EnsureSelectable(request, item));
        Assert.Throws<ArgumentException>(() => WarehouseSelectionRules.EnsureSelectable(request, Raw("outside")));
    }

    [Test]
    public void SceneId_UsesStableWarehouseId()
    {
        Assert.That(WarehouseSceneId.Value.Value, Is.EqualTo("module.warehouse"));
    }

    [Test]
    public void ContractsAssembly_DoesNotReferenceUnityEngineOrOtherSceneModules()
    {
        var references = typeof(WarehouseRequest).Assembly.GetReferencedAssemblies();
        Assert.That(references.Any(reference => reference.Name.StartsWith("UnityEngine")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Carving")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.PolishingWaxing")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Settlement")), Is.False);
    }

    private static WarehouseItemSnapshot Raw(string id) => new(id, id, WarehouseItemState.RawStone, null);
}
}