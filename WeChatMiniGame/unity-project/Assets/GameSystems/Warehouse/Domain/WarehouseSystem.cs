using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Warehouse.Domain
{

/// <summary>
/// 仓库系统的内存实现。它只管理业务物品所有权，不负责资产图映射、UI 或文件读写。
/// </summary>
public sealed class WarehouseSystem : IWarehouseSystem
{
    private readonly Dictionary<string, StoneData> _stones = new Dictionary<string, StoneData>();
    private readonly Dictionary<string, InProgressInkstoneData> _inProgress =
        new Dictionary<string, InProgressInkstoneData>();
    private readonly Dictionary<string, FinishedInkstoneData> _finished =
        new Dictionary<string, FinishedInkstoneData>();

    public event Action<WarehouseSnapshot> Changed;

    public void AddStone(StoneData stone)
    {
        AddUnique(_stones, stone, item => item.StoneId, "石头");
        NotifyChanged();
    }

    public bool TryGetStone(string stoneId, out StoneData stone) =>
        _stones.TryGetValue(RequireLookupId(stoneId, nameof(stoneId)), out stone);

    public bool TryTakeStone(string stoneId, out StoneData stone)
    {
        var removed = TryTake(_stones, RequireLookupId(stoneId, nameof(stoneId)), out stone);
        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    public void AddInProgressInkstone(InProgressInkstoneData inkstone)
    {
        AddUnique(_inProgress, inkstone, item => item.ProductionId, "制作中端砚");
        NotifyChanged();
    }

    public bool TryGetInProgressInkstone(string productionId, out InProgressInkstoneData inkstone) =>
        _inProgress.TryGetValue(RequireLookupId(productionId, nameof(productionId)), out inkstone);

    public bool TryTakeInProgressInkstone(string productionId, out InProgressInkstoneData inkstone)
    {
        var removed = TryTake(
            _inProgress,
            RequireLookupId(productionId, nameof(productionId)),
            out inkstone);
        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    public void AddFinishedInkstone(FinishedInkstoneData inkstone)
    {
        AddUnique(_finished, inkstone, item => item.InkstoneId, "成品端砚");
        NotifyChanged();
    }

    public bool TryGetFinishedInkstone(string inkstoneId, out FinishedInkstoneData inkstone) =>
        _finished.TryGetValue(RequireLookupId(inkstoneId, nameof(inkstoneId)), out inkstone);

    public bool TryTakeFinishedInkstone(string inkstoneId, out FinishedInkstoneData inkstone)
    {
        var removed = TryTake(_finished, RequireLookupId(inkstoneId, nameof(inkstoneId)), out inkstone);
        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    public WarehouseSnapshot CaptureSnapshot() => new WarehouseSnapshot(
        _stones.Values,
        _inProgress.Values,
        _finished.Values);

    public void Restore(WarehouseSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        // 先在临时字典中完整校验，确保失败时旧仓库不会被清空一半。
        var stones = BuildDictionary(snapshot.Stones, item => item.StoneId, "石头");
        var inProgress = BuildDictionary(
            snapshot.InProgressInkstones,
            item => item.ProductionId,
            "制作中端砚");
        var finished = BuildDictionary(
            snapshot.FinishedInkstones,
            item => item.InkstoneId,
            "成品端砚");

        ReplaceContents(_stones, stones);
        ReplaceContents(_inProgress, inProgress);
        ReplaceContents(_finished, finished);
        NotifyChanged();
    }

    private static void AddUnique<T>(
        IDictionary<string, T> dictionary,
        T item,
        Func<T, string> idSelector,
        string itemName)
        where T : class
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        var id = idSelector(item);
        if (dictionary.ContainsKey(id))
        {
            throw new InvalidOperationException($"{itemName} ID '{id}' 已存在于仓库中。");
        }

        dictionary.Add(id, item);
    }

    private static Dictionary<string, T> BuildDictionary<T>(
        IEnumerable<T> source,
        Func<T, string> idSelector,
        string itemName)
        where T : class
    {
        var result = new Dictionary<string, T>();
        foreach (var item in source)
        {
            AddUnique(result, item, idSelector, itemName);
        }

        return result;
    }

    private static bool TryTake<T>(IDictionary<string, T> dictionary, string id, out T item)
    {
        if (!dictionary.TryGetValue(id, out item))
        {
            return false;
        }

        dictionary.Remove(id);
        return true;
    }

    private static void ReplaceContents<T>(
        IDictionary<string, T> destination,
        IDictionary<string, T> source)
    {
        destination.Clear();
        foreach (var pair in source)
        {
            destination.Add(pair.Key, pair.Value);
        }
    }

    private static string RequireLookupId(string id, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("查询用业务 ID 不能为空。", parameterName);
        }

        return id.Trim();
    }

    private void NotifyChanged() => Changed?.Invoke(CaptureSnapshot());
}
}