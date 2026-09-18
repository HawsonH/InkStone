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
    public const int CurrentVersion = 1;

    private readonly IOrderSystem _system;

    public OrderSaveParticipant(IOrderSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var data = new OrderSaveDataV1();
        foreach (var order in _system.CaptureSnapshot().Orders)
        {
            data.Orders.Add(new OrderItemSaveDataV1
            {
                OrderId = order.OrderId,
                Price = order.Price,
                ShapeId = order.Filter.ShapeId,
                MaterialId = order.Filter.MaterialId,
                GradeId = order.Filter.GradeId,
                DesignId = order.Filter.DesignId,
                MinimumTotalScore = order.Filter.MinimumTotalScore,
                MaximumTotalScore = order.Filter.MaximumTotalScore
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
        if (section.Version != CurrentVersion)
            throw new SaveException($"不支持订单存档版本 {section.Version}。");

        var data = codec.DeserializeSection<OrderSaveDataV1>(section.PayloadJson);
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
            var order = new OrderData(item.OrderId, filter, item.Price);
            if (!ids.Add(order.OrderId)) throw new SaveException($"订单存档包含重复 ID：{order.OrderId}");
            orders.Add(order);
        }

        var target = new OrderSnapshot(orders);
        return new PreparedSaveRestore<OrderSnapshot>(_system.Restore, target, _system.CaptureSnapshot());
    }

    private sealed class OrderSaveDataV1
    {
        [JsonProperty("orders", Required = Required.Always)]
        public List<OrderItemSaveDataV1> Orders { get; set; } = new List<OrderItemSaveDataV1>();
    }

    private sealed class OrderItemSaveDataV1
    {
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
}
}