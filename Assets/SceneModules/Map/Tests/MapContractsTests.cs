using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Map.Tests
{

public sealed class MapContractsTests
{
    [Test]
    public void Snapshot_TrimsValuesAndHasGetterOnlyProperties()
    {
        var location = new MapLocationSnapshot(" id ", " name ", " description ", MapMaterial.DuanStone, " material ");
        Assert.That(location.Id, Is.EqualTo("id"));
        Assert.That(location.DisplayName, Is.EqualTo("name"));
        Assert.That(location.Description, Is.EqualTo("description"));
        Assert.That(location.MaterialDisplayName, Is.EqualTo("material"));
        Assert.That(typeof(MapLocationSnapshot).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Snapshot_RejectsMissingText(string? value)
    {
        Assert.Throws<ArgumentException>(() => New(value!, "n", "d", "m"));
        Assert.Throws<ArgumentException>(() => New("i", value!, "d", "m"));
        Assert.Throws<ArgumentException>(() => New("i", "n", value!, "m"));
        Assert.Throws<ArgumentException>(() => New("i", "n", "d", value!));
    }

    [Test]
    public void Material_HasExactlyRequiredValuesAndRejectsUndefinedValue()
    {
        Assert.That(Enum.GetNames(typeof(MapMaterial)), Is.EqualTo(new[] { "DuanStone", "SonghuaStone", "SheStone" }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MapLocationSnapshot("i", "n", "d", (MapMaterial)999, "m"));
    }

    [Test]
    public void Request_DefensivelyCopiesLocationsAndAllowsEmptyList()
    {
        var first = Location("first", MapMaterial.DuanStone);
        var second = Location("second", MapMaterial.SheStone);
        var source = new List<MapLocationSnapshot> { first };
        var request = new MapRequest(source);
        source[0] = second;
        source.Add(second);
        Assert.That(request.Locations, Has.Count.EqualTo(1));
        Assert.That(request.Locations[0], Is.SameAs(first));
        Assert.That(new MapRequest(Array.Empty<MapLocationSnapshot>()).Locations, Is.Empty);
        Assert.Throws<ArgumentNullException>(() => new MapRequest(null!));
        Assert.Throws<ArgumentException>(() => new MapRequest(new MapLocationSnapshot[] { null! }));
    }

    [Test]
    public void Result_EnforcesSelectionAndCancellationInvariants()
    {
        var location = Location("selected", MapMaterial.SonghuaStone);
        var selected = MapResult.Selected(location);
        var cancelled = MapResult.Cancelled();
        Assert.That(selected.Outcome, Is.EqualTo(MapOutcome.Selected));
        Assert.That(selected.SelectedLocation, Is.SameAs(location));
        Assert.That(cancelled.Outcome, Is.EqualTo(MapOutcome.Cancelled));
        Assert.That(cancelled.SelectedLocation, Is.Null);
        Assert.Throws<ArgumentNullException>(() => MapResult.Selected(null!));
        Assert.That(Enum.GetNames(typeof(MapOutcome)), Is.EqualTo(new[] { "Selected", "Cancelled" }));
    }

    [Test]
    public void SelectionRules_OnlyAcceptTheRequestInstance()
    {
        var inside = Location("same-id", MapMaterial.DuanStone);
        var request = new MapRequest(new[] { inside });
        Assert.DoesNotThrow(() => MapSelectionRules.EnsureSelectable(request, inside));
        Assert.Throws<ArgumentException>(() =>
            MapSelectionRules.EnsureSelectable(request, Location("same-id", MapMaterial.DuanStone)));
    }

    [Test]
    public void SceneId_IsStable()
    {
        Assert.That(MapSceneId.Value.Value, Is.EqualTo("module.map"));
    }

    private static MapLocationSnapshot New(string id, string name, string description, string materialName) =>
        new(id, name, description, MapMaterial.DuanStone, materialName);

    internal static MapLocationSnapshot Location(string id, MapMaterial material) =>
        new(id, "地点 " + id, "介绍 " + id, material, "材质 " + id);
}
}