using System.Collections.Generic;
using InkStone.GameSystems.GameFlow.Application;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{

internal sealed class FakeGameFlowOperations : IGameFlowOperations
{
    public readonly List<string> Calls = new List<string>();

    public FlowEntityOperationResult QuarryResult = FlowEntityOperationResult.Success("stone-1");
    public FlowEntityOperationResult DesignResult = FlowEntityOperationResult.Success("production-1");
    public FlowOperationResult CarvingResult = FlowOperationResult.Success();
    public FlowOperationResult PolishingWaxingResult = FlowOperationResult.Success();
    public FlowEntityOperationResult SettlementResult = FlowEntityOperationResult.Success("finished-1");
    public FlowOperationResult DeliveryResult = FlowOperationResult.Success();
    public FlowOperationResult SaleResult = FlowOperationResult.Success();
    public FlowRouteOperationResult WarehouseResult =
        FlowRouteOperationResult.Success(FlowRoute.Design("stone-1"));

    public FlowEntityOperationResult CompleteQuarry(string locationId, QuarryIntent intent)
    {
        Calls.Add($"Quarry:{locationId}");
        return QuarryResult;
    }

    public FlowEntityOperationResult ConfirmDesign(string stoneId, DesignIntent intent)
    {
        Calls.Add($"Design:{stoneId}");
        return DesignResult;
    }

    public FlowOperationResult CompleteCarving(string productionId, CarvingIntent intent)
    {
        Calls.Add($"Carving:{productionId}");
        return CarvingResult;
    }

    public FlowOperationResult CompletePolishingWaxing(
        string productionId,
        PolishingWaxingIntent intent)
    {
        Calls.Add($"PolishingWaxing:{productionId}");
        return PolishingWaxingResult;
    }

    public FlowEntityOperationResult ConfirmSettlement(string productionId)
    {
        Calls.Add($"Settlement:{productionId}");
        return SettlementResult;
    }

    public FlowOperationResult DeliverOrder(string orderId, string inkstoneId)
    {
        Calls.Add($"Delivery:{orderId}:{inkstoneId}");
        return DeliveryResult;
    }

    public FlowOperationResult SellInkstone(string inkstoneId)
    {
        Calls.Add($"Sale:{inkstoneId}");
        return SaleResult;
    }

    public FlowRouteOperationResult ResolveWarehouseSelection(
        string itemId,
        WarehouseSelectionKind suggestedKind)
    {
        Calls.Add($"Warehouse:{itemId}:{suggestedKind}");
        return WarehouseResult;
    }
}
}