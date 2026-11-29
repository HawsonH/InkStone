using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.GameSystems.Warehouse.Domain;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Participants;
using InkStone.Persistence.Runtime;
using NUnit.Framework;

namespace InkStone.Persistence.Tests
{
public sealed class WarehouseSaveParticipantTests
{
    [Test]
    public void PrepareRestore_WhenPolishingCompleted_RestoresWaxingStageAndScores()
    {
        var warehouse = new WarehouseSystem();
        var participant = new WarehouseSaveParticipant(warehouse);
        var section = new SaveSection(
            WarehouseSaveParticipant.Key,
            WarehouseSaveParticipant.CurrentVersion,
            "{\"stones\":[],\"inProgressInkstones\":[{\"productionId\":\"production-1\",\"sourceStone\":{\"stoneId\":\"stone-1\",\"rawStoneContentId\":\"raw.duan\",\"shapeId\":\"shape.rectangle\",\"materialId\":\"material.duan\",\"gradeId\":\"grade.good\",\"baseScore\":12},\"designId\":\"design.cloud-rectangle\",\"currentStage\":3,\"processScores\":[{\"stage\":0,\"score\":80},{\"stage\":1,\"score\":70},{\"stage\":2,\"score\":60}]}],\"finishedInkstones\":[]}");

        participant.PrepareRestore(section, new JsonSaveCodec()).Commit();

        Assert.That(warehouse.TryGetInProgressInkstone("production-1", out var restored), Is.True);
        Assert.That(restored.CurrentStage, Is.EqualTo(ProductionStage.Waxing));
        Assert.That(restored.ProcessScores, Has.Count.EqualTo(3));
        Assert.That(restored.ProcessScores[2].Stage, Is.EqualTo(ProductionStage.Polishing));
        Assert.That(restored.ProcessScores[2].Score, Is.EqualTo(60));
    }

    [Test]
    public void PrepareRestore_WhenLegacyDesignStageExists_RestoresItsSourceAsRawStone()
    {
        var warehouse = new WarehouseSystem();
        var participant = new WarehouseSaveParticipant(warehouse);
        var section = new SaveSection(
            WarehouseSaveParticipant.Key,
            WarehouseSaveParticipant.CurrentVersion,
            "{\"stones\":[],\"inProgressInkstones\":[{\"productionId\":\"production-1\",\"sourceStone\":{\"stoneId\":\"stone-design\",\"rawStoneContentId\":\"raw.duan\",\"shapeId\":\"shape.round\",\"materialId\":\"material.duan\",\"gradeId\":\"grade.good\",\"baseScore\":12},\"designId\":\"design.cloud\",\"currentStage\":0,\"processScores\":[]}],\"finishedInkstones\":[]}");

        participant.PrepareRestore(section, new JsonSaveCodec()).Commit();

        Assert.That(warehouse.TryGetStone("stone-design", out var stone), Is.True);
        Assert.That(stone.RawStoneContentId, Is.EqualTo("raw.duan"));
        Assert.That(warehouse.CaptureSnapshot().InProgressInkstones, Is.Empty);
    }
}
}
