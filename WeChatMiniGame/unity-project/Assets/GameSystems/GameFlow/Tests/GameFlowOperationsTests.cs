using System;
using System.Collections.Generic;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.GameSystems.Warehouse.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{

public sealed class GameFlowOperationsTests
{
    private CurrencySystem _currency;
    private StaminaSystem _stamina;
    private WarehouseSystem _warehouse;
    private OrderSystem _orders;
    private GameFlowOperations _operations;

    [SetUp]
    public void SetUp()
    {
        _currency = new CurrencySystem();
        _stamina = new StaminaSystem(10);
        _warehouse = new WarehouseSystem();
        _orders = new OrderSystem();
        var content = new InMemoryGameFlowContentCatalog(
            new[]
            {
                new FlowLocationDefinition(
                    "quarry-1", "采石场", "测试地点", "material-1", "端石", 3)
            },
            new[] { new FlowDesignDefinition("design-1", "云纹", "测试设计") });
        _operations = new GameFlowOperations(
            _currency,
            _stamina,
            _warehouse,
            _orders,
            content,
            new SequentialIds());
    }

    [Test]
    public void CompleteQuarry_WhenValid_ConsumesStaminaAndAddsStone()
    {
        var result = _operations.CompleteQuarry(
            "quarry-1",
            QuarryIntent.Completed("raw-stone.material-1.shape-1.001", "shape-1", "material-1", "grade-1", 10, QuarryNextDestination.OpenWarehouse));

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.EntityId, Is.EqualTo("stone-1"));
        Assert.That(_stamina.Current, Is.EqualTo(7));
        Assert.That(_warehouse.TryGetStone("stone-1", out var stone), Is.True);
        Assert.That(stone.RawStoneContentId, Is.EqualTo("raw-stone.material-1.shape-1.001"));
    }

    [Test]
    public void CompleteQuarry_WhenMaterialWasForged_DoesNotConsumeStamina()
    {
        var result = _operations.CompleteQuarry(
            "quarry-1",
            QuarryIntent.Completed("raw-1", "shape-1", "wrong-material", "grade-1", 10, QuarryNextDestination.OpenWarehouse));

        Assert.That(result.Failure, Is.EqualTo(FlowOperationFailure.RequirementNotMet));
        Assert.That(_stamina.Current, Is.EqualTo(10));
        Assert.That(_warehouse.CaptureSnapshot().Stones, Is.Empty);
    }

    [Test]
    public void PurchaseStamina_WhenAffordableAndNotFull_SpendsExactlyOneHundredAndRecoversOne()
    {
        _currency.Add(100);
        Assert.That(_stamina.TryConsume(1), Is.True);

        var result = _operations.PurchaseStamina();

        Assert.That(result.Succeeded, Is.True);
        Assert.That(_currency.Coins, Is.Zero);
        Assert.That(_stamina.Current, Is.EqualTo(10));
        Assert.That(result.CurrentStamina, Is.EqualTo(10));
    }

    [Test]
    public void PurchaseStamina_WhenFull_LeavesCurrencyAndStaminaUntouched()
    {
        _currency.Add(100);

        var result = _operations.PurchaseStamina();

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Failure, Is.EqualTo(FlowOperationFailure.InvalidState));
        Assert.That(_currency.Coins, Is.EqualTo(100));
        Assert.That(_stamina.Current, Is.EqualTo(10));
    }

    [Test]
    public void PurchaseStamina_WhenCoinsAreInsufficient_LeavesStaminaUntouched()
    {
        Assert.That(_stamina.TryConsume(1), Is.True);

        var result = _operations.PurchaseStamina();

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Failure, Is.EqualTo(FlowOperationFailure.RequirementNotMet));
        Assert.That(_currency.Coins, Is.Zero);
        Assert.That(_stamina.Current, Is.EqualTo(9));
    }

    [Test]
    public void ProductionOperations_CompleteEachStageAndCreateFinishedInkstoneExactlyOnce()
    {
        var quarry = _operations.CompleteQuarry(
            "quarry-1",
            QuarryIntent.Completed("raw-1", "shape-1", "material-1", "grade-1", 10, QuarryNextDestination.OpenWarehouse));
        var design = _operations.ConfirmDesign(
            quarry.EntityId,
            DesignIntent.Confirmed("design-1", 20));

        Assert.That(_operations.CompleteCarving(
            design.EntityId,
            CarvingIntent.Completed(30)).Succeeded, Is.True);
        Assert.That(_operations.CompletePolishingWaxing(
            design.EntityId,
            PolishingWaxingIntent.CompletedPolishing(40)).Succeeded, Is.True);
        Assert.That(_warehouse.TryGetInProgressInkstone(design.EntityId, out var afterPolishing), Is.True);
        Assert.That(afterPolishing.CurrentStage, Is.EqualTo(ProductionStage.Waxing));
        Assert.That(afterPolishing.ProcessScores.Count, Is.EqualTo(3));
        Assert.That(_operations.CompletePolishingWaxing(
            design.EntityId,
            PolishingWaxingIntent.CompletedPolishing(40)).Failure,
            Is.EqualTo(FlowOperationFailure.InvalidState));
        var completion = _operations.CompletePolishingWaxing(
            design.EntityId,
            PolishingWaxingIntent.CompletedWaxing(50));

        Assert.That(completion.Succeeded, Is.True);
        Assert.That(completion.FinishedInkstoneId, Is.EqualTo("finished-1"));
        Assert.That(_warehouse.TryGetInProgressInkstone(design.EntityId, out _), Is.False);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-1", out var finished), Is.True);
        Assert.That(finished.TotalScore, Is.EqualTo(82));
        Assert.That(finished.Value, Is.EqualTo(560));

        var duplicateCompletion = _operations.CompletePolishingWaxing(
            design.EntityId,
            PolishingWaxingIntent.CompletedWaxing(50));
        Assert.That(duplicateCompletion.Failure, Is.EqualTo(FlowOperationFailure.NotFound));
        Assert.That(_warehouse.CaptureSnapshot().FinishedInkstones, Has.Count.EqualTo(1));
    }

    [Test]
    public void FinalizeLegacySettlements_ConvertsOnceAndIsIdempotent()
    {
        _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "legacy-production",
            CreateStone("legacy-stone"),
            "design-1",
            ProductionStage.Settlement,
            new[]
            {
                new ProcessScore(ProductionStage.Design, 70),
                new ProcessScore(ProductionStage.Carving, 80),
                new ProcessScore(ProductionStage.Polishing, 90),
                new ProcessScore(ProductionStage.Waxing, 100)
            }));

        var first = _operations.FinalizeLegacySettlements();
        var second = _operations.FinalizeLegacySettlements();

        Assert.That(first.Succeeded, Is.True);
        Assert.That(first.MigratedCount, Is.EqualTo(1));
        Assert.That(second.Succeeded, Is.True);
        Assert.That(second.MigratedCount, Is.Zero);
        Assert.That(_warehouse.TryGetInProgressInkstone("legacy-production", out _), Is.False);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-1", out _), Is.True);
        Assert.That(_warehouse.CaptureSnapshot().FinishedInkstones, Has.Count.EqualTo(1));
    }

    [Test]
    public void DeliverOrder_WhenMatching_TransfersBothEntitiesAndAwardsCoins()
    {
        var finished = CreateFinished("finished-1", 80);
        _warehouse.AddFinishedInkstone(finished);
        _orders.AddOrder(new OrderData(
            "order-1",
            new FinishedInkstoneFilter(minimumTotalScore: 50),
            200));

        var result = _operations.DeliverOrder("order-1", "finished-1");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(_currency.Coins, Is.EqualTo(200));
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-1", out _), Is.False);
        Assert.That(_orders.TryGetOrder("order-1", out _), Is.False);
    }

    [Test]
    public void DeliverOrder_WhenRequirementDoesNotMatch_KeepsAllState()
    {
        _warehouse.AddFinishedInkstone(CreateFinished("finished-1", 40));
        _orders.AddOrder(new OrderData(
            "order-1",
            new FinishedInkstoneFilter(minimumTotalScore: 50),
            200));

        var result = _operations.DeliverOrder("order-1", "finished-1");

        Assert.That(result.Failure, Is.EqualTo(FlowOperationFailure.RequirementNotMet));
        Assert.That(_currency.Coins, Is.Zero);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-1", out _), Is.True);
        Assert.That(_orders.TryGetOrder("order-1", out _), Is.True);
    }

    [Test]
    public void DeliverOrder_WithoutInkstoneId_UsesLowestMatchingScoreAndStableId()
    {
        _warehouse.AddFinishedInkstone(CreateFinished("finished-high", 90));
        _warehouse.AddFinishedInkstone(CreateFinished("finished-b", 60));
        _warehouse.AddFinishedInkstone(CreateFinished("finished-a", 60));
        _orders.AddOrder(new OrderData(
            "order-1",
            new FinishedInkstoneFilter(minimumTotalScore: 50),
            200));

        var result = _operations.DeliverOrder("order-1");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-a", out _), Is.False);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-b", out _), Is.True);
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-high", out _), Is.True);
    }

    [Test]
    public void ResolveWarehouseSelection_UsesAuthoritativeStageAfterValidatingItemKind()
    {
        _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            CreateStone("stone-x"),
            "design-1",
            ProductionStage.Settlement,
            Array.Empty<ProcessScore>()));

        var result = _operations.ResolveWarehouseSelection(
            "production-1",
            WarehouseSelectionKind.InProgressInkstone);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Route.Kind, Is.EqualTo(FlowRouteKind.Settlement));
    }

    [Test]
    public void ResolveWarehouseSelection_WhenSubmittedKindDoesNotMatch_ReturnsConflict()
    {
        _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            CreateStone("stone-x"),
            "design-1",
            ProductionStage.Carving,
            Array.Empty<ProcessScore>()));

        var result = _operations.ResolveWarehouseSelection(
            "production-1",
            WarehouseSelectionKind.Stone);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Failure, Is.EqualTo(FlowOperationFailure.Conflict));
    }

    [Test]
    public void ResolveWarehouseSelection_WhenPolishingWasSaved_ResumesWaxingScene()
    {
        _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            CreateStone("stone-x"),
            "design-1",
            ProductionStage.Waxing,
            new[]
            {
                new ProcessScore(ProductionStage.Design, 80),
                new ProcessScore(ProductionStage.Carving, 70),
                new ProcessScore(ProductionStage.Polishing, 60)
            }));

        var result = _operations.ResolveWarehouseSelection(
            "production-1",
            WarehouseSelectionKind.InProgressInkstone);

        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Route.Kind, Is.EqualTo(FlowRouteKind.PolishingWaxing));
        Assert.That(result.Route.TargetId, Is.EqualTo("production-1"));
    }

    [Test]
    public void SellInkstone_WhenValid_RemovesEntityAndAwardsAppraisedValue()
    {
        _warehouse.AddFinishedInkstone(CreateFinished("finished-1", 80));

        var result = _operations.SellInkstone("finished-1");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(_currency.Coins, Is.EqualTo(560));
        Assert.That(_warehouse.TryGetFinishedInkstone("finished-1", out _), Is.False);
    }

    private static StoneData CreateStone(string id) =>
        new StoneData(id, "shape-1", "material-1", "grade-1", 10);

    private static FinishedInkstoneData CreateFinished(string id, int totalScore) =>
        new FinishedInkstoneData(
            id,
            CreateStone($"source-{id}"),
            "design-1",
            Array.Empty<ProcessScore>(),
            totalScore);

    private sealed class SequentialIds : IFlowEntityIdGenerator
    {
        public string NewStoneId() => "stone-1";
        public string NewProductionId() => "production-1";
        public string NewFinishedInkstoneId() => "finished-1";
    }
}
}
