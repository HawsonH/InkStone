using System;
using System.Collections.Generic;
using InkStone.GameSystems.Order.Contracts;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;

namespace InkStone.Persistence.Participants
{

public sealed class OrderSaveParticipant : ISaveParticipant
{
    public const string Key = "orders";
    public const int CurrentVersion = 2;

    private readonly IOrderSystem _system;

    public OrderSaveParticipant(IOrderSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var data = new OrderSaveDataV2();
        foreach (var order in _system.CaptureSnapshot().Orders)
        {
            data.Orders.Add(new OrderItemSaveDataV1
            {
                OrderId = order.OrderId,
                DefinitionId = order.DefinitionId,
                Price = order.Price,
                ShapeId = order.Filter.ShapeId,
                MaterialId = order.Filter.MaterialId,
                GradeId = order.Filter.GradeId,
                DesignId = order.Filter.DesignId,
                MinimumTotalScore = order.Filter.MinimumTotalScore,
                MaximumTotalScore = order.Filter.MaximumTotalScore
            });
        }

        foreach (var record in _system.CaptureSnapshot().CompletedRecords)
        {
            data.CompletedRecords.Add(new OrderCompletionSaveDataV2
            {
                OrderId = record.OrderId,
                DefinitionId = record.DefinitionId,
                InkstoneId = record.InkstoneId,
                RawStoneContentId = record.RawStoneContentId,
                DesignId = record.DesignId,
                Quality = (int)record.Quality,
                TotalScore = record.TotalScore,
                Value = record.Value,
                RewardCoins = record.RewardCoins,
                CompletedAtUtc = record.CompletedAtUtc
            });
        }

        return new CapturedSaveSection(Key, CurrentVersion, data);
    }

    public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec)
    {
        if (section == null) throw new ArgumentNullException(nameof(section));
        if (codec == null) throw new ArgumentNullException(nameof(codec));
        if (!string.Equals(section.Key, Key, StringComparison.Ordinal))
            throw new SaveException($"订单参与者不能读取区段 '{section.Key}'。");
        if (section.Version != 1 && section.Version != CurrentVersion)
            throw new SaveException($"不支持订单存档版本 {section.Version}。");

        var data = section.Version == 1
            ? MigrateV1(codec.DeserializeSection<OrderSaveDataV1>(section.PayloadJson))
            : codec.DeserializeSection<OrderSaveDataV2>(section.PayloadJson);
        var orders = new List<OrderData>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in data.Orders)
        {
            if (item == null) throw new SaveException("订单存档包含空订单。");
            var filter = new FinishedInkstoneFilter(
                item.ShapeId,
                item.MaterialId,
                item.GradeId,
                item.DesignId,
                item.MinimumTotalScore,
                item.MaximumTotalScore);
            var order = new OrderData(item.OrderId, filter, item.Price, item.DefinitionId);
            if (!ids.Add(order.OrderId)) throw new SaveException($"订单存档包含重复 ID：{order.OrderId}");
            orders.Add(order);
        }

        var records = new List<OrderCompletionRecord>();
        foreach (var item in data.CompletedRecords)
        {
            if (item == null) throw new SaveException("Order save contains null completion record.");
            try
            {
                records.Add(new OrderCompletionRecord(
                    item.OrderId, item.DefinitionId, item.InkstoneId, item.RawStoneContentId,
                    item.DesignId, (InkStone.GameSystems.Warehouse.Contracts.InkstoneQuality)item.Quality,
                    item.TotalScore, item.Value, item.RewardCoins, item.CompletedAtUtc));
            }
            catch (Exception exception) when (exception is ArgumentException || exception is ArgumentOutOfRangeException)
            {
                throw new SaveException("Order completion record is invalid.", exception);
            }
        }

        var target = new OrderSnapshot(orders, records);
        return new PreparedSaveRestore<OrderSnapshot>(_system.Restore, target, _system.CaptureSnapshot());
    }

    private sealed class OrderSaveDataV1
    {
        [JsonProperty("orders", Required = Required.Always)]
        public List<OrderItemSaveDataV1> Orders { get; set; } = new List<OrderItemSaveDataV1>();
    }

    private sealed class OrderItemSaveDataV1
    {
        [JsonProperty("definitionId", Required = Required.Default)] public string DefinitionId { get; set; }
        [JsonProperty("orderId", Required = Required.Always)] public string OrderId { get; set; }
        [JsonProperty("price", Required = Required.Always)] public int Price { get; set; }
        [JsonProperty("shapeId", Required = Required.AllowNull)] public string ShapeId { get; set; }
        [JsonProperty("materialId", Required = Required.AllowNull)] public string MaterialId { get; set; }
        [JsonProperty("gradeId", Required = Required.AllowNull)] public string GradeId { get; set; }
        [JsonProperty("designId", Required = Required.AllowNull)] public string DesignId { get; set; }
        [JsonProperty("minimumTotalScore", Required = Required.AllowNull)]
        public int? MinimumTotalScore { get; set; }
        [JsonProperty("maximumTotalScore", Required = Required.AllowNull)]
        public int? MaximumTotalScore { get; set; }
    }

    private sealed class OrderSaveDataV2
    {
        [JsonProperty("orders", Required = Required.Always)]
        public List<OrderItemSaveDataV1> Orders { get; set; } = new List<OrderItemSaveDataV1>();

        [JsonProperty("completedRecords", Required = Required.Always)]
        public List<OrderCompletionSaveDataV2> CompletedRecords { get; set; } = new List<OrderCompletionSaveDataV2>();
    }

    private sealed class OrderCompletionSaveDataV2
    {
        [JsonProperty("orderId", Required = Required.Always)] public string OrderId { get; set; }
        [JsonProperty("definitionId", Required = Required.Always)] public string DefinitionId { get; set; }
        [JsonProperty("inkstoneId", Required = Required.Always)] public string InkstoneId { get; set; }
        [JsonProperty("rawStoneContentId", Required = Required.Always)] public string RawStoneContentId { get; set; }
        [JsonProperty("designId", Required = Required.Always)] public string DesignId { get; set; }
        [JsonProperty("quality", Required = Required.Always)] public int Quality { get; set; }
        [JsonProperty("totalScore", Required = Required.Always)] public int TotalScore { get; set; }
        [JsonProperty("value", Required = Required.Always)] public int Value { get; set; }
        [JsonProperty("rewardCoins", Required = Required.Always)] public int RewardCoins { get; set; }
        [JsonProperty("completedAtUtc", Required = Required.Always)] public DateTimeOffset CompletedAtUtc { get; set; }
    }

    private static OrderSaveDataV2 MigrateV1(OrderSaveDataV1 source)
    {
        var target = new OrderSaveDataV2();
        foreach (var item in source.Orders)
        {
            if (item != null && string.IsNullOrWhiteSpace(item.DefinitionId))
            {
                item.DefinitionId = item.OrderId;
            }
            target.Orders.Add(item);
        }
        return target;
    }
}
}