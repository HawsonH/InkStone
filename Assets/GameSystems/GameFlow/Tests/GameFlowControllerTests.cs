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
    public async Task RunAsync_FullProductionPath_UsesStableRoutesAndOperations()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(HomeIntent.OpenMap());
        scenes.Enqueue(MapIntent.TravelRequested("quarry-1"));
        scenes.Enqueue(QuarryIntent.Completed("raw-1", "shape-1", "material-1", "grade-1", 10));
        scenes.Enqueue(WarehouseIntent.ItemSelected("stone-1", WarehouseSelectionKind.Stone));
        scenes.Enqueue(DesignIntent.Confirmed("design-1", 20));
        scenes.Enqueue(CarvingIntent.Completed(30));
        scenes.Enqueue(PolishingWaxingIntent.CompletedBoth(40, 50));
        scenes.Enqueue(SettlementIntent.Confirmed());
        scenes.Enqueue(WarehouseIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[]
        {
            "Home", "Map", "Quarry:quarry-1", "Warehouse", "Design:stone-1",
            "Carving:production-1", "PolishingWaxing:production-1",
            "Settlement:production-1", "Warehouse", "Home"
        }));
        Assert.That(operations.Calls, Is.EqualTo(new[]
        {
            "Quarry:quarry-1", "Warehouse:stone-1:Stone", "Design:stone-1",
            "Carving:production-1", "PolishingWaxing:production-1",
            "Settlement:production-1"
        }));
    }

    [Test]
    public async Task RunAsync_AfterOrderDelivery_ReopensOrderUntilCancelled()
    {
        var scenes = new FakeGameFlowSceneGateway();
        var operations = new FakeGameFlowOperations();
        scenes.Enqueue(HomeIntent.OpenOrders());
        scenes.Enqueue(OrderIntent.DeliveryRequested("order-1", "inkstone-1"));
        scenes.Enqueue(OrderIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(new[] { "Home", "Order", "Order", "Home" }));
        Assert.That(operations.Calls, Is.EqualTo(new[] { "Delivery:order-1:inkstone-1" }));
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
        scenes.Enqueue(QuarryIntent.Completed("raw", "shape", "material", "grade", 1));
        scenes.Enqueue(MapIntent.Cancelled());
        scenes.Enqueue(HomeIntent.ExitRequested());

        await new GameFlowController(scenes, operations).RunAsync(CancellationToken.None);

        Assert.That(scenes.Calls, Is.EqualTo(
            new[] { "Home", "Map", "Quarry:quarry-1", "Map", "Home" }));
    }
}
}