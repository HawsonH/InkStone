using System.Threading;
using System.Threading.Tasks;

namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>
/// GameFlow 对可交互场景的稳定调用边界。
/// 实现负责把业务状态转换成具体 SceneModule Request，并把 Result 转回稳定 Intent。
/// </summary>
public interface IGameFlowSceneGateway
{
    Task<HomeIntent> ShowHomeAsync(CancellationToken cancellationToken);

    Task<MapIntent> ShowMapAsync(CancellationToken cancellationToken);

    Task<QuarryIntent> ShowQuarryAsync(string locationId, CancellationToken cancellationToken);

    Task<WarehouseIntent> ShowWarehouseAsync(CancellationToken cancellationToken);

    Task<DesignIntent> ShowDesignAsync(string stoneId, CancellationToken cancellationToken);

    Task<CarvingIntent> ShowCarvingAsync(string productionId, CancellationToken cancellationToken);

    Task<PolishingWaxingIntent> ShowPolishingWaxingAsync(
        string productionId,
        CancellationToken cancellationToken);

    Task<SettlementIntent> ShowSettlementAsync(
        string productionId,
        CancellationToken cancellationToken);

    Task<OrderIntent> ShowOrderAsync(CancellationToken cancellationToken);

    Task<ShopIntent> ShowShopAsync(CancellationToken cancellationToken);
}
}