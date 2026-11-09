namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>
/// GameFlow 使用的原子业务提交边界。场景只表达玩家意图，状态修改统一在此执行。
/// </summary>
public interface IGameFlowOperations
{
    FlowMigrationOperationResult FinalizeLegacySettlements();

    FlowEntityOperationResult CompleteQuarry(string locationId, QuarryIntent intent);

    FlowQuarryRoundOperationResult CompleteQuarryRound(string locationId, string roundId);

    FlowStaminaPurchaseOperationResult PurchaseStamina();

    FlowEntityOperationResult ConfirmDesign(string stoneId, DesignIntent intent);

    FlowOperationResult CompleteCarving(string productionId, CarvingIntent intent);

    FlowProductionOperationResult CompletePolishingWaxing(
        string productionId,
        PolishingWaxingIntent intent);

    FlowEntityOperationResult ConfirmSettlement(string productionId);

    FlowOperationResult DeliverOrder(string orderId);

    FlowOperationResult DeliverOrder(string orderId, string inkstoneId);

    FlowOperationResult SellInkstone(string inkstoneId);

    FlowRouteOperationResult ResolveWarehouseSelection(
        string itemId,
        WarehouseSelectionKind expectedKind);
}
}
