using System;
using InkStone.GameContent.Art;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Warehouse.Tests
{
public sealed class WarehouseSnapshotAndVisualTests
{
    [Test]
    public void FinishedSnapshot_RequiresSourceDesignQualityAndValue()
    {
        var stone = Stone();
        Assert.Throws<ArgumentException>(() => new WarehouseItemSnapshot(
            "finished-1", "山水砚", WarehouseItemKind.FinishedInkstone, null, 88,
            stone, "design.mountain", "山水砚", null, 560));
        var snapshot = new WarehouseItemSnapshot(
            "finished-1", "山水砚", WarehouseItemKind.FinishedInkstone, null, 88,
            stone, "design.mountain", "山水砚", "上品", 560);
        Assert.That(snapshot.SourceStone, Is.SameAs(stone));
        Assert.That(snapshot.Value, Is.EqualTo(560));
    }

    [Test]
    public void FinishedSnapshot_ExposesCopiedProcessScoresForDetails()
    {
        var scores = new[]
        {
            new ProcessScoreSnapshot(ProductionStep.Design, "设计", 91),
            new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 82),
            new ProcessScoreSnapshot(ProductionStep.Polishing, "打磨", 78),
            new ProcessScoreSnapshot(ProductionStep.Waxing, "上蜡", 88)
        };
        var snapshot = new WarehouseItemSnapshot(
            "finished-1", "山水砚", WarehouseItemKind.FinishedInkstone, null, 85,
            Stone(), "design.mountain", "山水砚", "上品", 560, scores);

        Assert.That(snapshot.ProcessScores, Has.Count.EqualTo(4));
        Assert.That(snapshot.ProcessScores[2].Step, Is.EqualTo(ProductionStep.Polishing));
        Assert.That(snapshot.ProcessScores[2].Score, Is.EqualTo(78));
    }

    [TestCase(ProductionStep.Design, "stone/inkstone/raw.duan/design.mountain/draft/thumbnail", "stone/raw/raw.duan/main")]
    [TestCase(ProductionStep.Carving, "stone/inkstone/raw.duan/design.mountain/process/carving/001", "stone/inkstone/raw.duan/design.mountain/process/carving/001")]
    [TestCase(ProductionStep.Polishing, "stone/inkstone/raw.duan/design.mountain/process/polishing/001", "stone/inkstone/raw.duan/design.mountain/process/polishing/001")]
    [TestCase(ProductionStep.Waxing, "stone/inkstone/raw.duan/design.mountain/process/waxing/001", "stone/inkstone/raw.duan/design.mountain/process/waxing/001")]
    [TestCase(ProductionStep.Settlement, "stone/inkstone/raw.duan/design.mountain/finished/thumbnail", "stone/inkstone/raw.duan/design.mountain/finished/thumbnail")]
    public void InProgressVisual_UsesStableContentKeyAndFallback(ProductionStep stage, string exactKey, string fallbackKey)
    {
        var catalog = new RecordingCatalog();
        var item = new WarehouseItemSnapshot("work-1", "山水砚", WarehouseItemKind.InProgressInkstone, stage, null,
            Stone(), "design.mountain", "山水砚", null, null);

        WarehouseItemVisualResolver.Resolve(catalog, item);

        Assert.That(catalog.LastExactKey, Is.EqualTo(exactKey));
        Assert.That(catalog.LastResolveKey, Is.EqualTo(fallbackKey));
    }

    [Test]
    public void RawAndFinishedVisuals_UseTheirOwnFallbackKinds()
    {
        var rawCatalog = new RecordingCatalog();
        WarehouseItemVisualResolver.Resolve(rawCatalog, new WarehouseItemSnapshot(
            "stone-1", "端溪原石", WarehouseItemKind.Stone, null, null, Stone(), null, null, null, null));
        Assert.That(rawCatalog.LastResolveKey, Is.EqualTo("stone/raw/raw.duan/main"));

        var finishedCatalog = new RecordingCatalog();
        WarehouseItemVisualResolver.Resolve(finishedCatalog, new WarehouseItemSnapshot(
            "finished-1", "山水砚", WarehouseItemKind.FinishedInkstone, null, 95, Stone(),
            "design.mountain", "山水砚", "绝品", 1300));
        Assert.That(finishedCatalog.LastResolveKey, Is.EqualTo("stone/inkstone/raw.duan/design.mountain/finished/thumbnail"));
    }

    private static StoneSnapshot Stone() => new StoneSnapshot(
        "stone-1", "raw.duan", "端溪原石", "shape.round", "圆形", "material.duan", "端石", "grade.good", "良质", 18);

    private sealed class RecordingCatalog : IArtSpriteCatalog
    {
        public string LastExactKey { get; private set; }
        public string LastResolveKey { get; private set; }
        public bool TryGetExact(ArtAssetKey key, out UnityEngine.Sprite sprite) { LastExactKey = key.Value; sprite = null; return false; }
        public bool TryResolve(ArtAssetKey key, out UnityEngine.Sprite sprite) { LastResolveKey = key.Value; sprite = null; return false; }
        public UnityEngine.Sprite GetRequired(ArtAssetKey key) => throw new NotSupportedException();
        public System.Collections.Generic.IReadOnlyList<UnityEngine.Sprite> GetProcessFrames(
            string rawStoneContentId,
            string designId,
            ProcessVisualStage stage) => Array.Empty<UnityEngine.Sprite>();
        public bool TryGetProcessFramesExact(
            string rawStoneContentId,
            string designId,
            ProcessVisualStage stage,
            out System.Collections.Generic.IReadOnlyList<UnityEngine.Sprite> frames,
            out string error)
        {
            frames = Array.Empty<UnityEngine.Sprite>();
            error = "not configured";
            return false;
        }
    }
}
}
