using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 仓库在某一时刻的完整业务快照。
/// 构造时复制集合，防止外部随后修改原列表而污染系统状态。
/// </summary>
public sealed class WarehouseSnapshot
{
    private readonly IReadOnlyList<StoneData> _stones;
    private readonly IReadOnlyList<InProgressInkstoneData> _inProgressInkstones;
    private readonly IReadOnlyList<FinishedInkstoneData> _finishedInkstones;

    public WarehouseSnapshot(
        IEnumerable<StoneData> stones,
        IEnumerable<InProgressInkstoneData> inProgressInkstones,
        IEnumerable<FinishedInkstoneData> finishedInkstones)
    {
        _stones = CopyNotNull(stones, nameof(stones));
        _inProgressInkstones = CopyNotNull(inProgressInkstones, nameof(inProgressInkstones));
        _finishedInkstones = CopyNotNull(finishedInkstones, nameof(finishedInkstones));
    }

    public IReadOnlyList<StoneData> Stones => _stones;

    public IReadOnlyList<InProgressInkstoneData> InProgressInkstones => _inProgressInkstones;

    public IReadOnlyList<FinishedInkstoneData> FinishedInkstones => _finishedInkstones;

    private static IReadOnlyList<T> CopyNotNull<T>(IEnumerable<T> source, string parameterName)
        where T : class
    {
        if (source == null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var copy = new List<T>();
        foreach (var item in source)
        {
            if (item == null)
            {
                throw new ArgumentException("仓库快照不能包含空项目。", parameterName);
            }

            copy.Add(item);
        }

        return copy.AsReadOnly();
    }
}
}