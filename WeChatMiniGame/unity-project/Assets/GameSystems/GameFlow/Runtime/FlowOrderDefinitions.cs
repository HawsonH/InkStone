using System;
using System.Collections.Generic;
using InkStone.GameSystems.Order.Contracts;

namespace InkStone.GameSystems.GameFlow.Runtime
{

public sealed class FlowOrderDefinition
{
    public FlowOrderDefinition(
        string definitionId,
        string displayName,
        string description,
        FinishedInkstoneFilter filter,
        int rewardCoins)
    {
        if (string.IsNullOrWhiteSpace(definitionId)) throw new ArgumentException("Definition id is required.", nameof(definitionId));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        if (rewardCoins <= 0) throw new ArgumentOutOfRangeException(nameof(rewardCoins));
        DefinitionId = definitionId.Trim();
        DisplayName = displayName.Trim();
        Description = description.Trim();
        Filter = filter ?? throw new ArgumentNullException(nameof(filter));
        RewardCoins = rewardCoins;
    }

    public string DefinitionId { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public FinishedInkstoneFilter Filter { get; }
    public int RewardCoins { get; }
}

public interface IOrderPoolService
{
    IReadOnlyList<FlowOrderDefinition> Definitions { get; }
    void EnsureActiveOrders();
    bool TryGetDefinition(string definitionId, out FlowOrderDefinition definition);
}

public sealed class OrderPoolService : IOrderPoolService
{
    private const int ActiveOrderCapacity = 3;
    private readonly IOrderSystem _orders;
    private readonly IReadOnlyList<FlowOrderDefinition> _definitions;
    private readonly Dictionary<string, FlowOrderDefinition> _definitionsById;

    public OrderPoolService(IOrderSystem orders, IEnumerable<FlowOrderDefinition> definitions)
    {
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        if (definitions == null) throw new ArgumentNullException(nameof(definitions));
        var definitionsCopy = new List<FlowOrderDefinition>();
        _definitionsById = new Dictionary<string, FlowOrderDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (definition == null) throw new ArgumentException("Definitions cannot contain null.", nameof(definitions));
            if (!_definitionsById.TryAdd(definition.DefinitionId, definition))
            {
                throw new ArgumentException($"Duplicate definition id: {definition.DefinitionId}", nameof(definitions));
            }
            definitionsCopy.Add(definition);
        }
        if (definitionsCopy.Count < 3) throw new ArgumentException("At least three definitions are required.", nameof(definitions));
        _definitions = definitionsCopy.AsReadOnly();
    }

    public IReadOnlyList<FlowOrderDefinition> Definitions => _definitions;

    public bool TryGetDefinition(string definitionId, out FlowOrderDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
        {
            definition = null;
            return false;
        }

        return _definitionsById.TryGetValue(definitionId.Trim(), out definition);
    }

    public void EnsureActiveOrders()
    {
        var snapshot = _orders.CaptureSnapshot();
        var migrated = new List<OrderData>(snapshot.Orders.Count);
        var changed = false;
        foreach (var order in snapshot.Orders)
        {
            var builtIn = order.DefinitionId == "order.common" || order.DefinitionId == "order.elegant" ||
                order.DefinitionId == "order.collector";
            if (builtIn && _definitionsById.TryGetValue(order.DefinitionId, out var definition) &&
                order.Filter.MaximumTotalScore.HasValue && !definition.Filter.MaximumTotalScore.HasValue)
            {
                migrated.Add(new OrderData(order.OrderId, definition.Filter, order.Price, order.DefinitionId));
                changed = true;
            }
            else migrated.Add(order);
        }
        if (changed)
        {
            _orders.Restore(new OrderSnapshot(migrated, snapshot.CompletedRecords));
            snapshot = _orders.CaptureSnapshot();
        }
        var missing = ActiveOrderCapacity - snapshot.Orders.Count;
        if (missing <= 0) return;

        var activeDefinitions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var order in snapshot.Orders) activeDefinitions.Add(order.DefinitionId);
        var sorted = new List<FlowOrderDefinition>(_definitions);
        sorted.Sort((left, right) => GetLastCompletion(left.DefinitionId, snapshot).CompareTo(GetLastCompletion(right.DefinitionId, snapshot)));

        foreach (var definition in sorted)
        {
            if (missing == 0) break;
            if (activeDefinitions.Contains(definition.DefinitionId)) continue;
            _orders.AddOrder(new OrderData(
                $"order.{Guid.NewGuid():N}",
                definition.Filter,
                definition.RewardCoins,
                definition.DefinitionId));
            activeDefinitions.Add(definition.DefinitionId);
            missing--;
        }
    }

    private static DateTimeOffset GetLastCompletion(string definitionId, OrderSnapshot snapshot)
    {
        foreach (var record in snapshot.CompletedRecords)
        {
            if (string.Equals(record.DefinitionId, definitionId, StringComparison.Ordinal))
            {
                return record.CompletedAtUtc;
            }
        }
        return DateTimeOffset.MinValue;
    }
}
}
