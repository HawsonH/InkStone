using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map.Tests
{

public sealed class MapSceneRootTests
{
    private GameObject _owner = null!;
    private MapSceneRoot _root = null!;
    private RectTransform _container = null!;
    private Text _empty = null!;
    private Text _feedback = null!;
    private Button _return = null!;

    [SetUp]
    public void SetUp()
    {
        _owner = new GameObject("MapSceneRoot");
        _root = _owner.AddComponent<MapSceneRoot>();
        _container = new GameObject("LocationsContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        _container.SetParent(_owner.transform);
        var template = CreateRow();
        _empty = Text("EmptyText", _owner.transform);
        _feedback = Text("FeedbackText", _owner.transform);
        _return = Button("ReturnButton", _owner.transform);
        var serialized = new UnityEditor.SerializedObject(_root);
        serialized.FindProperty("_locationsContainer").objectReferenceValue = _container;
        serialized.FindProperty("_locationRowTemplate").objectReferenceValue = template;
        serialized.FindProperty("_emptyText").objectReferenceValue = _empty;
        serialized.FindProperty("_feedbackText").objectReferenceValue = _feedback;
        serialized.FindProperty("_returnButton").objectReferenceValue = _return;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(_owner);

    [Test]
    public void RequestLocations_AreRenderedDynamically()
    {
        Start(new[] { MapContractsTests.Location("custom-a", MapMaterial.DuanStone), MapContractsTests.Location("custom-b", MapMaterial.SheStone) });
        var rows = Rows();
        Assert.That(rows.Select(row => row.name), Is.EqualTo(new[] { "LocationRow-custom-a", "LocationRow-custom-b" }));
        Assert.That(rows[0].GetComponentsInChildren<Text>(true).Single(text => text.name == "MaterialText").text, Is.EqualTo("Material: 材质 custom-a"));
        Assert.That(_empty.gameObject.activeSelf, Is.False);
    }

    [TestCase(0, MapMaterial.DuanStone)]
    [TestCase(1, MapMaterial.SonghuaStone)]
    [TestCase(2, MapMaterial.SheStone)]
    public void EachLocation_CanBeSelectedAndDisablesAllButtons(int index, MapMaterial expected)
    {
        var locations = ThreeLocations();
        Start(locations);
        var rows = Rows();
        rows[index].SelectButton.onClick.Invoke();
        _return.onClick.Invoke();
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(MapOutcome.Selected));
        Assert.That(result.SelectedLocation, Is.SameAs(locations[index]));
        Assert.That(result.SelectedLocation!.Material, Is.EqualTo(expected));
        Assert.That(rows.All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_return.interactable, Is.False);
        Assert.That(_feedback.text, Is.EqualTo($"Selected: {locations[index].DisplayName}"));
    }

    [Test]
    public void EmptyRequest_RendersNoRowsAndCanReturn()
    {
        Start(Array.Empty<MapLocationSnapshot>());
        Assert.That(Rows(), Is.Empty);
        Assert.That(_empty.gameObject.activeSelf, Is.True);
        Assert.That(_empty.text, Is.EqualTo("No locations are available."));
        _return.onClick.Invoke();
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(MapOutcome.Cancelled));
        Assert.That(result.SelectedLocation, Is.Null);
        Assert.That(_feedback.text, Is.EqualTo("Map selection cancelled."));
        Assert.That(_return.interactable, Is.False);
    }

    private void Start(IReadOnlyList<MapLocationSnapshot> locations)
    {
        var context = new SceneModuleContext(MapSceneId.Value, CancellationToken.None, new SilentLogger());
        _root.Initialize(context);
        _root.Initialize(context, new MapRequest(locations));
        ((ISceneModule)_root).Start();
    }

    private MapLocationRowView[] Rows() => _container.GetComponentsInChildren<MapLocationRowView>(false);

    private MapLocationRowView CreateRow()
    {
        var owner = new GameObject("LocationRowTemplate", typeof(RectTransform), typeof(MapLocationRowView));
        owner.transform.SetParent(_container);
        var row = owner.GetComponent<MapLocationRowView>();
        var serialized = new UnityEditor.SerializedObject(row);
        serialized.FindProperty("_nameText").objectReferenceValue = Text("LocationNameText", owner.transform);
        serialized.FindProperty("_descriptionText").objectReferenceValue = Text("LocationDescriptionText", owner.transform);
        serialized.FindProperty("_materialText").objectReferenceValue = Text("MaterialText", owner.transform);
        serialized.FindProperty("_selectButton").objectReferenceValue = Button("SelectButton", owner.transform);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        owner.SetActive(false);
        return row;
    }

    private static Text Text(string name, Transform parent)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Text));
        owner.transform.SetParent(parent);
        return owner.GetComponent<Text>();
    }

    private static Button Button(string name, Transform parent)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Button));
        owner.transform.SetParent(parent);
        return owner.GetComponent<Button>();
    }

    private static IReadOnlyList<MapLocationSnapshot> ThreeLocations() => new[]
    {
        MapContractsTests.Location("duan", MapMaterial.DuanStone),
        MapContractsTests.Location("songhua", MapMaterial.SonghuaStone),
        MapContractsTests.Location("she", MapMaterial.SheStone)
    };

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}