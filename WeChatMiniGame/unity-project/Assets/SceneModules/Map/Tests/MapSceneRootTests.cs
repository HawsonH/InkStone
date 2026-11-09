using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using InkStone.Shared;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map.Tests
{

public sealed class MapSceneRootTests
{
    private const string ScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";

    private MapSceneRoot _root = null!;

    [SetUp]
    public void SetUp()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        _root = scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<MapSceneRoot>(true))
            .Single();
    }

    [TearDown]
    public void TearDown() => _root.Dispose();

    [Test]
    public void RequestLocations_ConfigureAuthoredRegions()
    {
        var locations = new[] { Location("location.duan-quarry") };
        Start(locations);

        Assert.That(ActiveMarkers(), Has.Length.EqualTo(1));
        _root.SelectRegion(0);
        Assert.That(_root.SelectedRegionIndex, Is.EqualTo(0));
        Assert.That(_root.MapDescription, Does.Contain("石材：端石"));
        Assert.That(_root.CanEnterQuarry, Is.True);
    }

    [Test]
    public void RegisteredLocation_CanCompleteDirectMapSelection()
    {
        var locations = new[] { Location("location.duan-quarry") };
        Start(locations);

        _root.SelectRegion(0);
        Assert.That(_root.SelectedRegionIndex, Is.EqualTo(0));
        Assert.That(_root.CanEnterQuarry, Is.True);

        _root.EnterQuarry();
        Assert.That(_root.Completion.IsCompleted, Is.True);
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(MapOutcome.TravelRequested));
        Assert.That(result.LocationId, Is.EqualTo(locations[0].LocationId));
        Assert.That(_root.CanEnterQuarry, Is.False);
    }

    [Test]
    public void LockedOrExhaustedLocation_StaysOnMapAndDoesNotComplete()
    {
        var locations = new[]
        {
            new MapLocationSnapshot("location.duan-quarry", "锁定地点", "描述", "material.duan", "端石", 1, false, "尚未解锁"),
            new MapLocationSnapshot("location.duan-quarry", "疲劳地点", "描述", "material.duan", "端石", 3, true)
        };
        Start(locations, currentStamina: 2);

        _root.SelectRegion(0);
        Assert.That(_root.CanEnterQuarry, Is.False);
        _root.EnterQuarry();
        Assert.That(_root.Completion.IsCompleted, Is.False);
        Assert.That(_root.FeedbackMessage, Does.Contain("尚未解锁"));

        _root.HideFeedback();
        _root.SelectRegion(1);
        Assert.That(_root.CanEnterQuarry, Is.False);
        _root.EnterQuarry();
        Assert.That(_root.Completion.IsCompleted, Is.False);
        Assert.That(_root.FeedbackMessage, Does.Contain("体力不足"));
    }

    [Test]
    public void EmptyRequest_DisablesRegionSelectionAndCanReturn()
    {
        Start(Array.Empty<MapLocationSnapshot>());

        Assert.That(ActiveMarkers(), Is.Empty);
        _root.SelectRegion(0);
        Assert.That(_root.SelectedRegionIndex, Is.EqualTo(-1));
        Assert.That(_root.CanEnterQuarry, Is.False);

        _root.ReturnToEntrance();
        Assert.That(_root.Completion.IsCompleted, Is.True);
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(MapOutcome.Cancelled));
        Assert.That(result.LocationId, Is.Null);
    }

    [Test]
    public void MarkerPosition_RefreshesAfterTheCoveredMapRectChanges()
    {
        Start(new[] { Location("location.duan-quarry") });
        var marker = ActiveMarkers().Single();
        var mapPaper = _root.gameObject.scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Image>(true))
            .Single(image => image.name == "MapPaper");
        var cover = mapPaper.GetComponent<FullscreenCoverImage>();

        _root.RefreshLayoutIfNeeded();
        var initialPosition = marker.RectTransform.localPosition;
        cover.enabled = false;
        mapPaper.rectTransform.sizeDelta *= .75f;

        _root.RefreshLayoutIfNeeded();

        Assert.That((marker.RectTransform.localPosition - initialPosition).sqrMagnitude, Is.GreaterThan(.01f));
    }

    private void Start(IReadOnlyList<MapLocationSnapshot> locations, int currentStamina = 20)
    {
        var context = new SceneModuleContext(MapSceneId.Value, CancellationToken.None, new SilentLogger());
        _root.Initialize(context);
        _root.Initialize(context, new MapRequest(locations, currentStamina));
        ((ISceneModule)_root).Start();

        // Direct EditMode interaction should not start presentation coroutines.
        _root.enabled = false;
    }

    private static MapLocationSnapshot Location(string id) => new(
        id,
        "端溪采石场",
        "已开放的端石采集地点。",
        "material.duan",
        "端石",
        1,
        true);

    private MapLocationMarkerView[] ActiveMarkers() => _root.gameObject.scene.GetRootGameObjects()
        .SelectMany(owner => owner.GetComponentsInChildren<MapLocationMarkerView>(true))
        .Where(marker => marker.gameObject.activeInHierarchy)
        .ToArray();

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}
