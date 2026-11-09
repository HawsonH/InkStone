using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.GameFlow.SceneModules;
using InkStone.GameSystems.GameFlow.Tests.Fakes;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.GameSystems.Warehouse.Domain;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
public sealed class SceneModuleGameFlowGatewayTests
{
    [Test]
    public async Task ShowFinishedSettlementAsync_UsesSavedFinishedInkstoneWithoutMutatingInventory()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<SettlementRequest, SettlementResult>(
            SettlementSceneId.Value,
            SettlementResult.Confirmed());
        var gateway = CreateGateway(navigator, out _, out _, out var warehouse, out _);
        var finished = new FinishedInkstoneData(
            "finished-1",
            new StoneData("stone-1", "raw-stone-1", "shape-1", "material-1", "grade-1", 12),
            "design-1",
            new[]
            {
                new ProcessScore(ProductionStage.Design, 80),
                new ProcessScore(ProductionStage.Carving, 90),
                new ProcessScore(ProductionStage.Polishing, 100),
                new ProcessScore(ProductionStage.Waxing, 100)
            },
            92);
        warehouse.AddFinishedInkstone(finished);

        var intent = await gateway.ShowFinishedSettlementAsync("finished-1", CancellationToken.None);

        Assert.That(intent.Kind, Is.EqualTo(SettlementIntentKind.Confirmed));
        var request = (SettlementRequest)navigator.LastRequest;
        Assert.That(request.ProductionId, Is.EqualTo("finished-1"));
        Assert.That(request.DesignId, Is.EqualTo("design-1"));
        Assert.That(request.TotalScore, Is.EqualTo(92));
        Assert.That(request.ProcessScores, Has.Count.EqualTo(4));
        Assert.That(warehouse.CaptureSnapshot().FinishedInkstones, Has.Count.EqualTo(1));
        Assert.That(warehouse.TryGetFinishedInkstone("finished-1", out _), Is.True);
    }

    [Test]
    public async Task ShowWarehouseAsync_MapsSaleRequestToStableIntent()
    {
        var navigator = new FakeSceneNavigator();
        var gateway = CreateGateway(navigator, out _, out _, out _, out _);
        navigator.Enqueue<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            WarehouseResult.SaleRequested("finished-1"));

        var intent = await gateway.ShowWarehouseAsync(
            null, null, WarehouseEntryMode.Browse, CancellationToken.None);

        Assert.That(intent.Kind, Is.EqualTo(WarehouseIntentKind.SaleRequested));
        Assert.That(intent.ItemId, Is.EqualTo("finished-1"));
    }
    [Test]
    public async Task ShowHomeAsync_BuildsCurrentSnapshotAndMapsResultToStableIntent()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<HomeRequest, HomeResult>(HomeSceneId.Value, HomeResult.OpenWarehouse());
        var gateway = CreateGateway(navigator, out var currency, out var stamina, out _, out _);
        currency.Add(12);
        stamina.TryConsume(3);

        var intent = await gateway.ShowHomeAsync(CancellationToken.None);

        Assert.That(intent.Kind, Is.EqualTo(HomeIntentKind.OpenWarehouse));
        var request = (HomeRequest)navigator.LastRequest;
        Assert.That(request.Coins, Is.EqualTo(12));
        Assert.That(request.CurrentStamina, Is.EqualTo(7));
        Assert.That(request.MaximumStamina, Is.EqualTo(10));
    }

    [Test]
    public async Task ShowQuarryAsync_WhenSelectionRequested_PreservesCompletionDestination()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<QuarryRequest, QuarryResult>(
            QuarrySceneId.Value,
            QuarryResult.Succeeded(QuarryCompletionAction.OpenDesign));
        var gateway = CreateGateway(navigator, out _, out _, out _, out _);

        var intent = await gateway.ShowQuarryAsync("quarry-1", CancellationToken.None);

        Assert.That(intent.Kind, Is.EqualTo(QuarryIntentKind.Navigate));
        Assert.That(intent.NextDestination, Is.EqualTo(QuarryNextDestination.OpenDesign));
    }
    [Test]
    public async Task ShowWarehouseAsync_MapsInProgressStageToStableSelectionKind()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            WarehouseResult.ItemSelected("production-1", WarehouseItemKind.InProgressInkstone));
        var gateway = CreateGateway(navigator, out _, out _, out var warehouse, out _);
        warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            new StoneData("stone-1", "shape-1", "material-1", "grade-1", 10),
            "design-1",
            ProductionStage.Waxing,
            Array.Empty<ProcessScore>()));

        var intent = await gateway.ShowWarehouseAsync(
            null,
            null,
            WarehouseEntryMode.Browse,
            CancellationToken.None);

        Assert.That(intent.SelectionKind, Is.EqualTo(WarehouseSelectionKind.InProgressInkstone));
        var request = (WarehouseRequest)navigator.LastRequest;
        Assert.That(request.Items, Has.Count.EqualTo(1));
        Assert.That(request.Items[0].CurrentStep.Value.ToString(), Is.EqualTo("Waxing"));
    }

    [Test]
    public async Task ShowWarehouseAsync_FromWorkshop_PrioritizesInProgressWork()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            WarehouseResult.Cancelled());
        var gateway = CreateGateway(navigator, out _, out _, out var warehouse, out _);
        warehouse.AddStone(new StoneData("stone-1", "shape-1", "material-1", "grade-1", 10));
        warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            new StoneData("stone-2", "shape-1", "material-1", "grade-1", 10),
            "design-1",
            ProductionStage.Carving,
            Array.Empty<ProcessScore>()));

        await gateway.ShowWarehouseAsync(
            null,
            null,
            WarehouseEntryMode.Workshop,
            CancellationToken.None);

        var request = (WarehouseRequest)navigator.LastRequest;
        Assert.That(request.InitialCategory, Is.EqualTo(WarehouseItemKind.InProgressInkstone));
        Assert.That(request.FeedbackMessage, Is.EqualTo("请选择一件在制端砚继续加工。"));
    }

    [Test]
    public async Task ShowWarehouseAsync_FromWorkshopWithOnlyRawStone_GuidesDesignSelection()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            WarehouseResult.Cancelled());
        var gateway = CreateGateway(navigator, out _, out _, out var warehouse, out _);
        warehouse.AddStone(new StoneData("stone-1", "shape-1", "material-1", "grade-1", 10));

        await gateway.ShowWarehouseAsync(
            null,
            null,
            WarehouseEntryMode.Workshop,
            CancellationToken.None);

        var request = (WarehouseRequest)navigator.LastRequest;
        Assert.That(request.InitialCategory, Is.EqualTo(WarehouseItemKind.Stone));
        Assert.That(request.FeedbackMessage, Is.EqualTo("请选择一块原石开始设计。"));
    }

    [Test]
    public async Task ShowWarehouseAsync_FromWorkshopWithEmptyWarehouse_GuidesQuarryVisit()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            WarehouseResult.Cancelled());
        var gateway = CreateGateway(navigator, out _, out _, out _, out _);

        await gateway.ShowWarehouseAsync(
            null,
            null,
            WarehouseEntryMode.Workshop,
            CancellationToken.None);

        var request = (WarehouseRequest)navigator.LastRequest;
        Assert.That(request.InitialCategory, Is.EqualTo(WarehouseItemKind.Stone));
        Assert.That(request.FeedbackMessage, Is.EqualTo("暂无可加工原石，请先前往地图采石。"));
    }

    [Test]
    public async Task ShowMapAsync_UsesCatalogAndMapsTravelRequest()
    {
        var navigator = new FakeSceneNavigator();
        navigator.Enqueue<MapRequest, MapResult>(MapSceneId.Value, MapResult.TravelRequested("quarry-1"));
        var gateway = CreateGateway(navigator, out _, out _, out _, out _);

        var intent = await gateway.ShowMapAsync(CancellationToken.None);

        Assert.That(intent.Kind, Is.EqualTo(MapIntentKind.TravelRequested));
        Assert.That(intent.LocationId, Is.EqualTo("quarry-1"));
        var request = (MapRequest)navigator.LastRequest;
        Assert.That(request.Locations[0].StaminaCost, Is.EqualTo(3));
    }

    private static SceneModuleGameFlowGateway CreateGateway(
        FakeSceneNavigator navigator,
        out CurrencySystem currency,
        out StaminaSystem stamina,
        out WarehouseSystem warehouse,
        out OrderSystem orders)
    {
        currency = new CurrencySystem();
        stamina = new StaminaSystem(10);
        warehouse = new WarehouseSystem();
        orders = new OrderSystem();
        var content = new InMemoryGameFlowContentCatalog(
            new[]
            {
                new FlowLocationDefinition("quarry-1", "采石场", "测试地点", "material-1", "端石", 3)
            },
            new[] { new FlowDesignDefinition("design-1", "云纹", "测试设计") },
            new Dictionary<string, string>
            {
                ["shape-1"] = "圆形",
                ["material-1"] = "端石",
                ["grade-1"] = "上品",
                ["design-1"] = "云纹"
            });
        return new SceneModuleGameFlowGateway(navigator, currency, stamina, warehouse, orders, content);
    }
}
}
