using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace InkStone.GameContent.Art.Tests
{

public sealed class LocationCatalogTests
{
    private const string CatalogPath = "Assets/GameContent/Art/Locations/LocationCatalog.asset";

    [Test]
    public void DuanQuarryCatalog_IsTheSingleCompleteLocationSource()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(CatalogPath);

        Assert.That(catalog, Is.Not.Null);
        Assert.That(catalog.MapId, Is.EqualTo("map.zhaoqing"));
        Assert.That(catalog.MapOverview, Is.Not.Null);
        Assert.That(catalog.Locations, Has.Count.EqualTo(1));
        var entry = catalog.Locations.Single();
        Assert.That(entry.LocationId, Is.EqualTo("location.duan-quarry"));
        Assert.That(entry.MaterialId, Is.EqualTo("material.duan"));
        Assert.That(entry.StaminaCost, Is.EqualTo(1));
        Assert.That(entry.MapPin, Is.Not.Null);
        Assert.That(entry.Assets, Is.Not.Null);
        Assert.That(entry.Assets.LocationId, Is.EqualTo(entry.LocationId));
        Assert.That(entry.Assets.Background, Is.Not.Null);
        Assert.That(entry.Assets.Stone, Is.Not.Null);
        Assert.That(catalog.ValidateCatalog(), Is.Empty);
    }

    [Test]
    public void ArtCatalog_ProjectsLocationSpritesFromTheLocationCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>("Assets/GameContent/Config/ArtSpriteCatalog.asset");

        Assert.That(catalog, Is.Not.Null);
        Assert.That(catalog.TryGetExact(ArtAssetKey.Map("map.zhaoqing", MapSpriteRole.Overview), out _), Is.True);
        Assert.That(catalog.TryGetExact(ArtAssetKey.Location("location.duan-quarry", LocationSpriteRole.MapPin), out _), Is.True);
        Assert.That(catalog.TryGetExact(ArtAssetKey.Location("location.duan-quarry", LocationSpriteRole.QuarryBackground), out _), Is.True);
        Assert.That(catalog.TryGetExact(ArtAssetKey.Location("location.duan-quarry", LocationSpriteRole.QuarryStone), out _), Is.True);
    }
}
}
