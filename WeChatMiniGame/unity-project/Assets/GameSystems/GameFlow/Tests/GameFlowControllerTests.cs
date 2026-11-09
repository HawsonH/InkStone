using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Tests.Fakes;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{

public sealed class GameFlowControllerTests
{
    [Test]
    public async Task RunAsync_MigratesLegacySettlementsBeforeFirstSceneAndSavesOnce()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations
        {
            LegacySettlementMigrationResult = FlowMigrationOperationResult.Success(1)
        };
        var session = new RecordingSessionLifecycle();
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations, session).RunAsync(CancellationToken.None);

        Assert.That(operations.LegacySettlementMigrationCalls, Is.EqualTo(1));
        Assert.That(session.SaveCalls, Is.EqualTo(1));
        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home" }));
    }

    [Test]
    public async Task RunAsync_FullProductionPath_UsesStableRoutesAndOperations()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations
        {
            PolishingWaxingResult = FlowProductionOperationResult.Finished("finished-1")
        };
        scenes.Enqueue(HomeIntent.OpenMap());
        scenes.Enqueue(MapIntent.TravelRequested("quarry-1"));
        scenes.Enqueue(QuarryIntent.Navigate(QuarryNextDestination.OpenDesign));
        scenes.Enqueue(MaterialSelectionIntent.Selected("stone-1"));
        scenes.Enqueue(DesignIntent.Confirmed("design-1", 20));
        scenes.Enqueue(CarvingIntent.Completed(30));
        scenes.Enqueue(PolishingWaxingIntent.CompletedPolishing(40));
        scenes.Enqueue(PolishingWaxingIntent.CompletedWaxing(50));
        scenes.Enqueue(SettlementIntent.Confirmed());
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[]
        {
            "Home", "Map", "Quarry:quarry-1", "MaterialSelection", "Design:stone-1",
            "Carving:production-1", "PolishingWaxing:production-1",
            "PolishingWaxing:production-1", "FinishedSettlement:finished-1", "Warehouse:finished-1", "Home"
        }));
        Assert.That(operations.Calls, Is.EqualTo(new[]
        {
            "Warehouse:stone-1:Stone", "Design:stone-1", "Carving:production-1",
            "PolishingWaxing:production-1", "PolishingWaxing:production-1"
        }));
    }

    [Test]
    public async Task RunAsync_AfterOrderDelivery_ReopensOrderUntilCancelled()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(HomeIntent.OpenOrders());
        scenes.Enqueue(OrderIntent.DeliveryRequested("order-1"));
        scenes.Enqueue(OrderIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home", "Order", "Order", "Home" }));
        Assert.That(operations.Calls, Is.EqualTo(new[] { "Delivery:order-1" }));
    }

    [Test]
    public async Task RunAsync_WhenWorkshopIsCancelled_ReturnsToHome()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(HomeIntent.OpenWorkshop());
        scenes.Enqueue(MaterialSelectionIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home", "MaterialSelection", "Home" }));
    }

    [Test]
    public async Task RunAsync_WhenWarehouseIsCancelled_ReturnsToHome()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(HomeIntent.OpenWarehouse());
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home", "Warehouse", "Home" }));
    }

    [Test]
    public async Task RunAsync_WarehouseSalePersistsAndRefreshesWarehouse()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        var session = new RecordingSessionLifecycle();
        scenes.Enqueue(HomeIntent.OpenWarehouse());
        scenes.Enqueue(WarehouseIntent.SaleRequested("finished-1"));
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations, session).RunAsync(CancellationToken.None);

        Assert.That(operations.Calls, Is.EqualTo(new[] { "Sale:finished-1" }));
        Assert.That(session.SaveCalls, Is.EqualTo(1));
        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home", "Warehouse", "Warehouse", "Home" }));
        Assert.That(scenes.FeedbackMessages[1], Does.Contain("出售成功"));
    }

    [Test]
    public async Task RunAsync_WhenQuarryChoosesWarehouse_OpensWarehouse()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(QuarryIntent.Completed(
            "raw-1", "shape-1", "material-1", "grade-1", 10,
            QuarryNextDestination.OpenWarehouse));
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(
            scenes,
            operations,
            initialRoute: FlowRoute.Quarry("quarry-1")).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Quarry:quarry-1", "Warehouse", "Home" }));
    }
    [Test]
    public async Task RunAsync_WhenQuarrySubmissionFails_ReturnsToMap()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations
        {
            QuarryResult = FlowEntityOperationResult.Failed(
                FlowOperationFailure.InsufficientStamina)
        };
        scenes.Enqueue(HomeIntent.OpenMap());
        scenes.Enqueue(MapIntent.TravelRequested("quarry-1"));
        scenes.Enqueue(QuarryIntent.Completed("raw", "shape", "material", "grade", 1, QuarryNextDestination.OpenWarehouse));
        scenes.Enqueue(MapIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(
            new[] { "Home", "Map", "Quarry:quarry-1", "Map", "Home" }));
    }

    [Test]
    public async Task RunAsync_WhenLegacySettlementIsOpened_FinalizesThenShowsReadOnlyResult()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(SettlementIntent.Confirmed());
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(
            scenes,
            operations,
            initialRoute: FlowRoute.Settlement("production-1")).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[]
        {
            "FinishedSettlement:finished-1", "Warehouse:finished-1", "Home"
        }));
        Assert.That(operations.Calls, Is.EqualTo(new[] { "Settlement:production-1" }));
    }

    private sealed class RecordingSessionLifecycle : IGameFlowSessionLifecycle
    {
        public int SaveCalls { get; private set; }

        public Task<bool> SaveAfterMutationAsync(CancellationToken cancellationToken)
        {
            SaveCalls++;
            return Task.FromResult(true);
        }

        public void Quit()
        {
        }
    }
}
}
