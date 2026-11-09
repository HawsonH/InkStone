using System.Collections.Generic;
using InkStone.GameSystems.GameFlow.Application;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{

internal sealed class FakeGameFlowOperations : IGameFlowOperations
{
    public readonly List<string> Calls = new List<string>();

    public FlowMigrationOperationResult LegacySettlementMigrationResult =
        FlowMigrationOperationResult.Success(0);
    public int LegacySettlementMigrationCalls;
    public FlowEntityOperationResult QuarryResult = FlowEntityOperationResult.Success("stone-1");
    public FlowQuarryRoundOperationResult QuarryRoundResult =
        FlowQuarryRoundOperationResult.Success(new List<FlowQuarryReward>());
    public FlowStaminaPurchaseOperationResult StaminaPurchaseResult =
        FlowStaminaPurchaseOperationResult.Success(1, 20, 0);
    public FlowEntityOperationResult DesignResult = FlowEntityOperationResult.Success("production-1");
    public FlowOperationResult CarvingResult = FlowOperationResult.Success();
    public FlowProductionOperationResult PolishingWaxingResult = FlowProductionOperationResult.Advanced();
    public FlowEntityOperationResult SettlementResult = FlowEntityOperationResult.Success("finished-1");
    public FlowOperationResult DeliveryResult = FlowOperationResult.Success();
    public FlowOperationResult SaleResult = FlowOperationResult.Success();
    public FlowRouteOperationResult WarehouseResult =
        FlowRouteOperationResult.Success(FlowRoute.Design("stone-1"));

    public FlowMigrationOperationResult FinalizeLegacySettlements()
    {
        LegacySettlementMigrationCalls++;
        return LegacySettlementMigrationResult;
    }

    public FlowEntityOperationResult CompleteQuarry(string locationId, QuarryIntent intent)
    {
        Calls.Add($"Quarry:{locationId}");
        return QuarryResult;
    }

    public FlowQuarryRoundOperationResult CompleteQuarryRound(string locationId, string roundId)
    {
        Calls.Add($"QuarryRound:{locationId}:{roundId}");
        return QuarryRoundResult;
    }

    public FlowStaminaPurchaseOperationResult PurchaseStamina()
    {
        Calls.Add("StaminaPurchase");
        return StaminaPurchaseResult;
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

    public FlowProductionOperationResult CompletePolishingWaxing(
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

    public FlowOperationResult DeliverOrder(string orderId)
    {
        Calls.Add($"Delivery:{orderId}");
        return DeliveryResult;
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
        WarehouseSelectionKind expectedKind)
    {
        Calls.Add($"Warehouse:{itemId}:{expectedKind}");
        return WarehouseResult;
    }
}
}
