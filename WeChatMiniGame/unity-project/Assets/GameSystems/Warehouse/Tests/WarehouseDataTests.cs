using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.Warehouse.Tests
{

/// <summary>验证仓库公开数据对象的约束与集合不可变边界。</summary>
public sealed class WarehouseDataTests
{
    [Test]
    public void StoneData_TrimsAllStableConfigurationIds()
    {
        var stone = new StoneData(
            " stone-1 ",
            " raw-stone.duan.round.001 ",
            " round ",
            " duan ",
            " fine ",
            10);

        Assert.That(stone.StoneId, Is.EqualTo("stone-1"));
        Assert.That(stone.RawStoneContentId, Is.EqualTo("raw-stone.duan.round.001"));
        Assert.That(stone.ShapeId, Is.EqualTo("round"));
        Assert.That(stone.MaterialId, Is.EqualTo("duan"));
        Assert.That(stone.GradeId, Is.EqualTo("fine"));
    }

    [Test]
    public void InProgressInkstoneData_StoresDesignIdAndCopiesMutableScores()
    {
        var scores = new List<ProcessScore> { new ProcessScore(ProductionStage.Design, 20) };

        var inkstone = new InProgressInkstoneData(
            "production-1",
            CreateStone("stone-1"),
            " design-1 ",
            ProductionStage.Carving,
            scores);
        scores.Clear();

        Assert.That(inkstone.DesignId, Is.EqualTo("design-1"));
        Assert.That(inkstone.ProcessScores.Count, Is.EqualTo(1));
    }

    [Test]
    public void InProgressInkstoneData_RejectsDuplicateScoresForSameStage()
    {
        var duplicatedScores = new[]
        {
            new ProcessScore(ProductionStage.Carving, 10),
            new ProcessScore(ProductionStage.Carving, 20)
        };

        Assert.That(
            () => new InProgressInkstoneData(
                "production-1",
                CreateStone("stone-1"),
                "design-1",
                ProductionStage.Polishing,
                duplicatedScores),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void WarehouseSnapshot_CopiesMutableInputCollections()
    {
        var stones = new List<StoneData> { CreateStone("stone-1") };

        var snapshot = new WarehouseSnapshot(
            stones,
            Array.Empty<InProgressInkstoneData>(),
            Array.Empty<FinishedInkstoneData>());
        stones.Clear();

        Assert.That(snapshot.Stones.Count, Is.EqualTo(1));
    }

    private static StoneData CreateStone(string id) =>
        new StoneData(id, "shape.round", "material.duan", "grade.normal", 10);
}
}