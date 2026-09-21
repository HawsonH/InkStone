using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.GameFlow.Application;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{

internal sealed class FakeGameFlowSceneGateway : IGameFlowSceneGateway
{
    private readonly Queue<object> _intents = new Queue<object>();
    private readonly List<string> _calls = new List<string>();

    public IReadOnlyList<string> Calls => _calls;

    public void Enqueue(object intent) =>
        _intents.Enqueue(intent ?? throw new ArgumentNullException(nameof(intent)));

    public Task<HomeIntent> ShowHomeAsync(CancellationToken cancellationToken) =>
        Next<HomeIntent>("Home", cancellationToken);


    public Task<MapIntent> ShowMapAsync(CancellationToken cancellationToken) =>
        Next<MapIntent>("Map", cancellationToken);

    public Task<QuarryIntent> ShowQuarryAsync(string locationId, CancellationToken cancellationToken) =>
        Next<QuarryIntent>($"Quarry:{locationId}", cancellationToken);

    public Task<WarehouseIntent> ShowWarehouseAsync(CancellationToken cancellationToken) =>
        Next<WarehouseIntent>("Warehouse", cancellationToken);

    public Task<DesignIntent> ShowDesignAsync(string stoneId, CancellationToken cancellationToken) =>
        Next<DesignIntent>($"Design:{stoneId}", cancellationToken);

    public Task<CarvingIntent> ShowCarvingAsync(string productionId, CancellationToken cancellationToken) =>
        Next<CarvingIntent>($"Carving:{productionId}", cancellationToken);

    public Task<PolishingWaxingIntent> ShowPolishingWaxingAsync(
        string productionId,
        CancellationToken cancellationToken) =>
        Next<PolishingWaxingIntent>($"PolishingWaxing:{productionId}", cancellationToken);

    public Task<SettlementIntent> ShowSettlementAsync(
        string productionId,
        CancellationToken cancellationToken) =>
        Next<SettlementIntent>($"Settlement:{productionId}", cancellationToken);

    public Task<OrderIntent> ShowOrderAsync(CancellationToken cancellationToken) =>
        Next<OrderIntent>("Order", cancellationToken);

    public Task<ShopIntent> ShowShopAsync(CancellationToken cancellationToken) =>
        Next<ShopIntent>("Shop", cancellationToken);

    private Task<T> Next<T>(string call, CancellationToken cancellationToken) where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        _calls.Add(call);
        if (_intents.Count == 0)
        {
            throw new InvalidOperationException($"没有为 {call} 配置意图。");
        }

        if (_intents.Dequeue() is not T intent)
        {
            throw new InvalidOperationException($"{call} 的意图类型不匹配。");
        }

        return Task.FromResult(intent);
    }
}
}