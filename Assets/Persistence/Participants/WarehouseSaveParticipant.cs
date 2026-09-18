using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.Persistence.Contracts;
using Newtonsoft.Json;

namespace InkStone.Persistence.Participants
{

public sealed class WarehouseSaveParticipant : ISaveParticipant
{
    public const string Key = "warehouse";
    public const int CurrentVersion = 2;

    private readonly IWarehouseSystem _system;

    public WarehouseSaveParticipant(IWarehouseSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var snapshot = _system.CaptureSnapshot();
        var data = new WarehouseSaveDataV1();
        foreach (var stone in snapshot.Stones) data.Stones.Add(ToData(stone));
        foreach (var inkstone in snapshot.InProgressInkstones) data.InProgressInkstones.Add(ToData(inkstone));
        foreach (var inkstone in snapshot.FinishedInkstones) data.FinishedInkstones.Add(ToData(inkstone));
        return new CapturedSaveSection(Key, CurrentVersion, data);
    }

    public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec)
    {
        if (section == null) throw new ArgumentNullException(nameof(section));
        if (codec == null) throw new ArgumentNullException(nameof(codec));
        if (!string.Equals(section.Key, Key, StringComparison.Ordinal))
            throw new SaveException($"仓库参与者不能读取区段 '{section.Key}'。");
        if (section.Version != 1 && section.Version != CurrentVersion)
            throw new SaveException($"不支持仓库存档版本 {section.Version}。");

        var data = codec.DeserializeSection<WarehouseSaveDataV1>(section.PayloadJson);
        var stones = new List<StoneData>();
        var inProgress = new List<InProgressInkstoneData>();
        var finished = new List<FinishedInkstoneData>();
        var stoneIds = new HashSet<string>(StringComparer.Ordinal);
        var productionIds = new HashSet<string>(StringComparer.Ordinal);
        var inkstoneIds = new HashSet<string>(StringComparer.Ordinal);

        var allowLegacyContentIdFallback = section.Version == 1;
        foreach (var item in data.Stones)
        {
            var stone = ToDomain(item, allowLegacyContentIdFallback);
            EnsureUnique(stoneIds, stone.StoneId, "石头");
            stones.Add(stone);
        }

        foreach (var item in data.InProgressInkstones)
        {
            var inkstone = ToDomain(item, allowLegacyContentIdFallback);
            EnsureUnique(productionIds, inkstone.ProductionId, "制作中端砚");
            inProgress.Add(inkstone);
        }

        foreach (var item in data.FinishedInkstones)
        {
            var inkstone = ToDomain(item, allowLegacyContentIdFallback);
            EnsureUnique(inkstoneIds, inkstone.InkstoneId, "成品端砚");
            finished.Add(inkstone);
        }

        var target = new WarehouseSnapshot(stones, inProgress, finished);
        return new PreparedSaveRestore<WarehouseSnapshot>(_system.Restore, target, _system.CaptureSnapshot());
    }

    private static StoneSaveDataV1 ToData(StoneData value) => new StoneSaveDataV1
    {
        StoneId = value.StoneId,
        RawStoneContentId = value.RawStoneContentId,
        ShapeId = value.ShapeId,
        MaterialId = value.MaterialId,
        GradeId = value.GradeId,
        BaseScore = value.BaseScore
    };

    private static InProgressInkstoneSaveDataV1 ToData(InProgressInkstoneData value) =>
        new InProgressInkstoneSaveDataV1
        {
            ProductionId = value.ProductionId,
            SourceStone = ToData(value.SourceStone),
            DesignId = value.DesignId,
            CurrentStage = (int)value.CurrentStage,
            ProcessScores = ToData(value.ProcessScores)
        };

    private static FinishedInkstoneSaveDataV1 ToData(FinishedInkstoneData value) =>
        new FinishedInkstoneSaveDataV1
        {
            InkstoneId = value.InkstoneId,
            SourceStone = ToData(value.SourceStone),
            DesignId = value.DesignId,
            ProcessScores = ToData(value.ProcessScores),
            TotalScore = value.TotalScore
        };

    private static List<ProcessScoreSaveDataV1> ToData(IReadOnlyList<ProcessScore> values)
    {
        var result = new List<ProcessScoreSaveDataV1>();
        foreach (var value in values)
        {
            result.Add(new ProcessScoreSaveDataV1 { Stage = (int)value.Stage, Score = value.Score });
        }

        return result;
    }

    private static StoneData ToDomain(StoneSaveDataV1 value, bool allowLegacyContentIdFallback)
    {
        if (value == null) throw new SaveException("石头存档数据不能为空。");
        if (!allowLegacyContentIdFallback && string.IsNullOrWhiteSpace(value.RawStoneContentId))
            throw new SaveException("仓库 v2 存档中的石头缺少原石内容 ID。");
        return new StoneData(
            value.StoneId,
            allowLegacyContentIdFallback && string.IsNullOrWhiteSpace(value.RawStoneContentId)
                ? value.StoneId
                : value.RawStoneContentId,
            value.ShapeId,
            value.MaterialId,
            value.GradeId,
            value.BaseScore);
    }

    private static InProgressInkstoneData ToDomain(
        InProgressInkstoneSaveDataV1 value,
        bool allowLegacyContentIdFallback)
    {
        if (value == null) throw new SaveException("制作中端砚存档数据不能为空。");
        return new InProgressInkstoneData(
            value.ProductionId,
            ToDomain(value.SourceStone, allowLegacyContentIdFallback),
            value.DesignId,
            ToStage(value.CurrentStage),
            ToDomain(value.ProcessScores));
    }

    private static FinishedInkstoneData ToDomain(
        FinishedInkstoneSaveDataV1 value,
        bool allowLegacyContentIdFallback)
    {
        if (value == null) throw new SaveException("成品端砚存档数据不能为空。");
        return new FinishedInkstoneData(
            value.InkstoneId,
            ToDomain(value.SourceStone, allowLegacyContentIdFallback),
            value.DesignId,
            ToDomain(value.ProcessScores),
            value.TotalScore);
    }

    private static IReadOnlyList<ProcessScore> ToDomain(IEnumerable<ProcessScoreSaveDataV1> values)
    {
        if (values == null) throw new SaveException("工序分数集合不能为空。");
        var result = new List<ProcessScore>();
        foreach (var value in values)
        {
            if (value == null) throw new SaveException("工序分数集合包含空项。");
            result.Add(new ProcessScore(ToStage(value.Stage), value.Score));
        }

        return result;
    }

    private static ProductionStage ToStage(int value)
    {
        var stage = (ProductionStage)value;
        if (!Enum.IsDefined(typeof(ProductionStage), stage))
            throw new SaveException($"仓库存档包含未知制作阶段 {value}。");
        return stage;
    }

    private static void EnsureUnique(ISet<string> ids, string id, string itemName)
    {
        if (!ids.Add(id)) throw new SaveException($"仓库存档包含重复{itemName} ID：{id}");
    }

    private sealed class WarehouseSaveDataV1
    {
        [JsonProperty("stones", Required = Required.Always)]
        public List<StoneSaveDataV1> Stones { get; set; } = new List<StoneSaveDataV1>();

        [JsonProperty("inProgressInkstones", Required = Required.Always)]
        public List<InProgressInkstoneSaveDataV1> InProgressInkstones { get; set; } =
            new List<InProgressInkstoneSaveDataV1>();

        [JsonProperty("finishedInkstones", Required = Required.Always)]
        public List<FinishedInkstoneSaveDataV1> FinishedInkstones { get; set; } =
            new List<FinishedInkstoneSaveDataV1>();
    }

    private sealed class StoneSaveDataV1
    {
        [JsonProperty("stoneId", Required = Required.Always)] public string StoneId { get; set; }
        [JsonProperty("rawStoneContentId", Required = Required.Default)] public string RawStoneContentId { get; set; }
        [JsonProperty("shapeId", Required = Required.Always)] public string ShapeId { get; set; }
        [JsonProperty("materialId", Required = Required.Always)] public string MaterialId { get; set; }
        [JsonProperty("gradeId", Required = Required.Always)] public string GradeId { get; set; }
        [JsonProperty("baseScore", Required = Required.Always)] public int BaseScore { get; set; }
    }

    private sealed class ProcessScoreSaveDataV1
    {
        [JsonProperty("stage", Required = Required.Always)] public int Stage { get; set; }
        [JsonProperty("score", Required = Required.Always)] public int Score { get; set; }
    }

    private sealed class InProgressInkstoneSaveDataV1
    {
        [JsonProperty("productionId", Required = Required.Always)] public string ProductionId { get; set; }
        [JsonProperty("sourceStone", Required = Required.Always)] public StoneSaveDataV1 SourceStone { get; set; }
        [JsonProperty("designId", Required = Required.Always)] public string DesignId { get; set; }
        [JsonProperty("currentStage", Required = Required.Always)] public int CurrentStage { get; set; }
        [JsonProperty("processScores", Required = Required.Always)]
        public List<ProcessScoreSaveDataV1> ProcessScores { get; set; }
    }

    private sealed class FinishedInkstoneSaveDataV1
    {
        [JsonProperty("inkstoneId", Required = Required.Always)] public string InkstoneId { get; set; }
        [JsonProperty("sourceStone", Required = Required.Always)] public StoneSaveDataV1 SourceStone { get; set; }
        [JsonProperty("designId", Required = Required.Always)] public string DesignId { get; set; }
        [JsonProperty("processScores", Required = Required.Always)]
        public List<ProcessScoreSaveDataV1> ProcessScores { get; set; }
        [JsonProperty("totalScore", Required = Required.Always)] public int TotalScore { get; set; }
    }
}
}