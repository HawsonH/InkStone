using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.GameFlow.Runtime
{

public sealed class FlowLocationDefinition
{
    public FlowLocationDefinition(
        string locationId,
        string displayName,
        string description,
        string materialId,
        string materialDisplayName,
        int staminaCost,
        bool isUnlocked = true,
        string lockReason = null,
        FlowQuarryDropDefinition quarryDrops = null)
    {
        LocationId = FlowContentGuards.RequireText(locationId, nameof(locationId));
        DisplayName = FlowContentGuards.RequireText(displayName, nameof(displayName));
        Description = FlowContentGuards.RequireText(description, nameof(description));
        MaterialId = FlowContentGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = FlowContentGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        if (staminaCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(staminaCost));
        }

        if (isUnlocked && !string.IsNullOrWhiteSpace(lockReason))
        {
            throw new ArgumentException("已解锁地点不能包含锁定原因。", nameof(lockReason));
        }

        StaminaCost = staminaCost;
        IsUnlocked = isUnlocked;
        LockReason = string.IsNullOrWhiteSpace(lockReason) ? null : lockReason.Trim();
        QuarryDrops = quarryDrops ?? FlowQuarryDropDefinition.CreateDefault(materialId);
    }

    public string LocationId { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public int StaminaCost { get; }
    public bool IsUnlocked { get; }
    public string LockReason { get; }
    public FlowQuarryDropDefinition QuarryDrops { get; }
}

public sealed class FlowQuarryDropDefinition
{
    public FlowQuarryDropDefinition(
        IReadOnlyList<FlowWeightedQuantity> quantities,
        IReadOnlyList<FlowWeightedRawStone> rawStones,
        IReadOnlyList<FlowWeightedGrade> grades)
    {
        Quantities = quantities ?? throw new ArgumentNullException(nameof(quantities));
        RawStones = rawStones ?? throw new ArgumentNullException(nameof(rawStones));
        Grades = grades ?? throw new ArgumentNullException(nameof(grades));
        if (Quantities.Count == 0 || RawStones.Count == 0 || Grades.Count == 0)
            throw new ArgumentException("采石掉落配置不能为空。");
    }

    public IReadOnlyList<FlowWeightedQuantity> Quantities { get; }
    public IReadOnlyList<FlowWeightedRawStone> RawStones { get; }
    public IReadOnlyList<FlowWeightedGrade> Grades { get; }

    public static FlowQuarryDropDefinition CreateDefault(string materialId) => new FlowQuarryDropDefinition(
        new[] { new FlowWeightedQuantity(1, 80), new FlowWeightedQuantity(2, 20) },
        new[] { new FlowWeightedRawStone($"raw-stone.{materialId}.rectangle", "shape.rectangle", materialId, 100) },
        new[]
        {
            new FlowWeightedGrade("grade.common", 12, 50), new FlowWeightedGrade("grade.fine", 14, 30),
            new FlowWeightedGrade("grade.superior", 16, 14), new FlowWeightedGrade("grade.rare", 18, 5),
            new FlowWeightedGrade("grade.supreme", 20, 1)
        });
}

public readonly struct FlowWeightedQuantity
{
    public FlowWeightedQuantity(int count, int weight) { if (count <= 0 || weight <= 0) throw new ArgumentOutOfRangeException(); Count = count; Weight = weight; }
    public int Count { get; }
    public int Weight { get; }
}

public readonly struct FlowWeightedRawStone
{
    public FlowWeightedRawStone(string rawStoneContentId, string shapeId, string materialId, int weight)
    { RawStoneContentId = FlowContentGuards.RequireText(rawStoneContentId, nameof(rawStoneContentId)); ShapeId = FlowContentGuards.RequireText(shapeId, nameof(shapeId)); MaterialId = FlowContentGuards.RequireText(materialId, nameof(materialId)); if (weight <= 0) throw new ArgumentOutOfRangeException(nameof(weight)); Weight = weight; }
    public string RawStoneContentId { get; }
    public string ShapeId { get; }
    public string MaterialId { get; }
    public int Weight { get; }
}

public readonly struct FlowWeightedGrade
{
    public FlowWeightedGrade(string gradeId, int baseScore, int weight)
    { GradeId = FlowContentGuards.RequireText(gradeId, nameof(gradeId)); if (baseScore < 0 || weight <= 0) throw new ArgumentOutOfRangeException(); BaseScore = baseScore; Weight = weight; }
    public string GradeId { get; }
    public int BaseScore { get; }
    public int Weight { get; }
}

public sealed class FlowDesignDefinition
{
    private readonly Func<StoneData, bool> _isAvailable;

    public FlowDesignDefinition(
        string designId,
        string displayName,
        string description,
        Func<StoneData, bool> isAvailable = null)
    {
        DesignId = FlowContentGuards.RequireText(designId, nameof(designId));
        DisplayName = FlowContentGuards.RequireText(displayName, nameof(displayName));
        Description = FlowContentGuards.RequireText(description, nameof(description));
        _isAvailable = isAvailable ?? (_ => true);
    }

    public string DesignId { get; }
    public string DisplayName { get; }
    public string Description { get; }

    public bool IsAvailableFor(StoneData stone) =>
        _isAvailable(stone ?? throw new ArgumentNullException(nameof(stone)));
}

/// <summary>场景展示和业务校验共同使用的静态内容查询边界。</summary>
public interface IGameFlowContentCatalog
{
    IReadOnlyList<FlowLocationDefinition> Locations { get; }

    bool TryGetLocation(string locationId, out FlowLocationDefinition location);

    IReadOnlyList<FlowDesignDefinition> GetAvailableDesigns(StoneData stone);

    bool IsDesignAvailable(StoneData stone, string designId);

    string GetStoneDisplayName(StoneData stone);

    string GetShapeDisplayName(string shapeId);

    string GetMaterialDisplayName(string materialId);

    string GetGradeDisplayName(string gradeId);

    string GetDesignDisplayName(string designId);

    string GetOrderDisplayName(string orderId);

    string GetOrderDescription(string orderId);
}

/// <summary>可由 Bootstrap 配置数据构建的纯内存内容目录。</summary>
public sealed class InMemoryGameFlowContentCatalog : IGameFlowContentCatalog
{
    private readonly IReadOnlyList<FlowLocationDefinition> _locations;
    private readonly IReadOnlyList<FlowDesignDefinition> _designs;
    private readonly Dictionary<string, FlowLocationDefinition> _locationsById;
    private readonly Dictionary<string, string> _displayNames;
    private readonly Dictionary<string, string> _orderDescriptions;

    public InMemoryGameFlowContentCatalog(
        IEnumerable<FlowLocationDefinition> locations,
        IEnumerable<FlowDesignDefinition> designs,
        IReadOnlyDictionary<string, string> displayNames = null,
        IReadOnlyDictionary<string, string> orderDescriptions = null)
    {
        _locations = CopyUnique(
            locations,
            item => item.LocationId,
            nameof(locations),
            out _locationsById);
        _designs = CopyUnique(
            designs,
            item => item.DesignId,
            nameof(designs),
            out Dictionary<string, FlowDesignDefinition> _);
        _displayNames = CopyTextDictionary(displayNames);
        _orderDescriptions = CopyTextDictionary(orderDescriptions);
    }

    public IReadOnlyList<FlowLocationDefinition> Locations => _locations;

    public bool TryGetLocation(string locationId, out FlowLocationDefinition location)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            location = null;
            return false;
        }

        return _locationsById.TryGetValue(locationId.Trim(), out location);
    }

    public IReadOnlyList<FlowDesignDefinition> GetAvailableDesigns(StoneData stone)
    {
        if (stone == null) throw new ArgumentNullException(nameof(stone));
        var available = new List<FlowDesignDefinition>();
        foreach (var design in _designs)
        {
            if (design.IsAvailableFor(stone))
            {
                available.Add(design);
            }
        }

        return available.AsReadOnly();
    }

    public bool IsDesignAvailable(StoneData stone, string designId)
    {
        if (stone == null) throw new ArgumentNullException(nameof(stone));
        if (string.IsNullOrWhiteSpace(designId)) return false;
        foreach (var design in _designs)
        {
            if (string.Equals(design.DesignId, designId.Trim(), StringComparison.Ordinal))
            {
                return design.IsAvailableFor(stone);
            }
        }

        return false;
    }

    public string GetStoneDisplayName(StoneData stone)
    {
        if (stone == null) throw new ArgumentNullException(nameof(stone));
        return Lookup(stone.RawStoneContentId, $"原石 {stone.RawStoneContentId}");
    }

    public string GetShapeDisplayName(string shapeId) => LookupRequired(shapeId);
    public string GetMaterialDisplayName(string materialId) => LookupRequired(materialId);
    public string GetGradeDisplayName(string gradeId) => LookupRequired(gradeId);
    public string GetDesignDisplayName(string designId) => LookupRequired(designId);
    public string GetOrderDisplayName(string orderId) => LookupRequired(orderId);

    public string GetOrderDescription(string orderId)
    {
        var id = FlowContentGuards.RequireText(orderId, nameof(orderId));
        return _orderDescriptions.TryGetValue(id, out var description)
            ? description
            : $"交付满足条件的成品以完成订单 {id}。";
    }

    private string LookupRequired(string id)
    {
        var normalized = FlowContentGuards.RequireText(id, nameof(id));
        return Lookup(normalized, normalized);
    }

    private string Lookup(string id, string fallback) =>
        _displayNames.TryGetValue(id, out var value) ? value : fallback;

    private static IReadOnlyList<T> CopyUnique<T>(
        IEnumerable<T> source,
        Func<T, string> idSelector,
        string parameterName,
        out Dictionary<string, T> byId)
        where T : class
    {
        if (source == null) throw new ArgumentNullException(parameterName);
        var copy = new List<T>();
        byId = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in source)
        {
            if (item == null) throw new ArgumentException("内容集合不能包含空项。", parameterName);
            var id = idSelector(item);
            if (!byId.TryAdd(id, item))
            {
                throw new ArgumentException($"内容 ID 重复：{id}", parameterName);
            }

            copy.Add(item);
        }

        return copy.AsReadOnly();
    }

    private static Dictionary<string, string> CopyTextDictionary(
        IReadOnlyDictionary<string, string> source)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (source == null) return result;
        foreach (var pair in source)
        {
            result.Add(
                FlowContentGuards.RequireText(pair.Key, nameof(source)),
                FlowContentGuards.RequireText(pair.Value, nameof(source)));
        }

        return result;
    }
}

internal static class FlowContentGuards
{
    public static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("内容文本不能为空。", parameterName);
        }

        return value.Trim();
    }
}
}
