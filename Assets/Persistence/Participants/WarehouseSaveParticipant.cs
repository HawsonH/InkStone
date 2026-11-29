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
    public const int CurrentVersion = 3;
    private readonly IWarehouseSystem _system;
    private readonly IInkstoneSettlementCalculator _settlementCalculator;

    public WarehouseSaveParticipant(IWarehouseSystem system, IInkstoneSettlementCalculator settlementCalculator = null)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _settlementCalculator = settlementCalculator ?? new InkstoneSettlementCalculator();
    }

    public string SectionKey => Key;

    public CapturedSaveSection Capture()
    {
        var snapshot = _system.CaptureSnapshot();
        var data = new WarehouseSaveData();
        foreach (var stone in snapshot.Stones) data.Stones.Add(ToData(stone));
        foreach (var inkstone in snapshot.InProgressInkstones) data.InProgressInkstones.Add(ToData(inkstone));
        foreach (var inkstone in snapshot.FinishedInkstones) data.FinishedInkstones.Add(ToData(inkstone));
        return new CapturedSaveSection(Key, CurrentVersion, data);
    }

    public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec)
    {
        if (section == null) throw new ArgumentNullException(nameof(section));
        if (codec == null) throw new ArgumentNullException(nameof(codec));
        if (!string.Equals(section.Key, Key, StringComparison.Ordinal)) throw new SaveException($"仓库参与者不能读取区段 '{section.Key}'。");
        if (section.Version != 1 && section.Version != 2 && section.Version != CurrentVersion) throw new SaveException($"不支持仓库存档版本 {section.Version}。");

        var data = codec.DeserializeSection<WarehouseSaveData>(section.PayloadJson);
        var legacyContent = section.Version == 1;
        var legacySettlement = section.Version != CurrentVersion;
        var stones = new List<StoneData>();
        var inProgress = new List<InProgressInkstoneData>();
        var finished = new List<FinishedInkstoneData>();
        foreach (var item in data.Stones) stones.Add(ToDomain(item, legacyContent));
        foreach (var item in data.InProgressInkstones)
        {
            var domainItem = ToDomain(item, legacyContent);
            if (domainItem.CurrentStage == ProductionStage.Design)
            {
                AddRecoveredDesignStone(stones, domainItem.SourceStone);
                continue;
            }

            inProgress.Add(domainItem);
        }
        foreach (var item in data.FinishedInkstones) finished.Add(ToDomain(item, legacyContent, legacySettlement));
        return new PreparedSaveRestore<WarehouseSnapshot>(_system.Restore, new WarehouseSnapshot(stones, inProgress, finished), _system.CaptureSnapshot());
    }

    private static void AddRecoveredDesignStone(ICollection<StoneData> stones, StoneData stone)
    {
        foreach (var existing in stones)
        {
            if (string.Equals(existing.StoneId, stone.StoneId, StringComparison.Ordinal)) return;
        }

        stones.Add(stone);
    }

    private static StoneSaveData ToData(StoneData value) => new StoneSaveData { StoneId = value.StoneId, RawStoneContentId = value.RawStoneContentId, ShapeId = value.ShapeId, MaterialId = value.MaterialId, GradeId = value.GradeId, BaseScore = value.BaseScore };
    private static InProgressSaveData ToData(InProgressInkstoneData value) => new InProgressSaveData { ProductionId = value.ProductionId, SourceStone = ToData(value.SourceStone), DesignId = value.DesignId, CurrentStage = (int)value.CurrentStage, ProcessScores = ToData(value.ProcessScores) };
    private static FinishedSaveData ToData(FinishedInkstoneData value) => new FinishedSaveData { InkstoneId = value.InkstoneId, SourceStone = ToData(value.SourceStone), DesignId = value.DesignId, ProcessScores = ToData(value.ProcessScores), TotalScore = value.TotalScore, Quality = (int)value.Quality, Value = value.Value };

    private static List<ProcessScoreSaveData> ToData(IReadOnlyList<ProcessScore> values)
    {
        var result = new List<ProcessScoreSaveData>();
        foreach (var value in values) result.Add(new ProcessScoreSaveData { Stage = (int)value.Stage, Score = value.Score });
        return result;
    }

    private static StoneData ToDomain(StoneSaveData value, bool legacyContent)
    {
        if (value == null) throw new SaveException("石头存档数据不能为空。");
        if (!legacyContent && string.IsNullOrWhiteSpace(value.RawStoneContentId)) throw new SaveException("仓库存档中的石头缺少原石内容 ID。");
        return new StoneData(value.StoneId, legacyContent && string.IsNullOrWhiteSpace(value.RawStoneContentId) ? value.StoneId : value.RawStoneContentId, value.ShapeId, value.MaterialId, value.GradeId, value.BaseScore);
    }

    private static InProgressInkstoneData ToDomain(InProgressSaveData value, bool legacyContent)
    {
        if (value == null) throw new SaveException("制作中端砚存档数据不能为空。");
        return new InProgressInkstoneData(value.ProductionId, ToDomain(value.SourceStone, legacyContent), value.DesignId, ToStage(value.CurrentStage), ToDomain(value.ProcessScores));
    }

    private FinishedInkstoneData ToDomain(FinishedSaveData value, bool legacyContent, bool legacySettlement)
    {
        if (value == null) throw new SaveException("成品端砚存档数据不能为空。");
        var stone = ToDomain(value.SourceStone, legacyContent);
        var scores = ToDomain(value.ProcessScores);
        var settlement = legacySettlement ? MigrateSettlement(stone, scores, value.TotalScore) : new InkstoneSettlementQuote(value.TotalScore, (InkstoneQuality)value.Quality, value.Value);
        return new FinishedInkstoneData(value.InkstoneId, stone, value.DesignId, scores, settlement);
    }

    private InkstoneSettlementQuote MigrateSettlement(StoneData stone, IReadOnlyList<ProcessScore> scores, int legacyScore)
    {
        var hasCarving = false; var hasPolishing = false; var hasWaxing = false;
        foreach (var score in scores) { hasCarving |= score.Stage == ProductionStage.Carving; hasPolishing |= score.Stage == ProductionStage.Polishing; hasWaxing |= score.Stage == ProductionStage.Waxing; }
        return hasCarving && hasPolishing && hasWaxing ? _settlementCalculator.Calculate(stone, scores) : _settlementCalculator.FromLegacyScore(legacyScore);
    }

    private static IReadOnlyList<ProcessScore> ToDomain(IEnumerable<ProcessScoreSaveData> values)
    {
        if (values == null) throw new SaveException("工序分数集合不能为空。");
        var result = new List<ProcessScore>();
        foreach (var value in values) { if (value == null) throw new SaveException("工序分数集合包含空项。"); result.Add(new ProcessScore(ToStage(value.Stage), value.Score)); }
        return result;
    }

    private static ProductionStage ToStage(int value)
    {
        var stage = (ProductionStage)value;
        if (!Enum.IsDefined(typeof(ProductionStage), stage)) throw new SaveException($"仓库存档包含未知制作阶段 {value}。");
        return stage;
    }

    private sealed class WarehouseSaveData
    {
        [JsonProperty("stones", Required = Required.Always)] public List<StoneSaveData> Stones { get; set; } = new List<StoneSaveData>();
        [JsonProperty("inProgressInkstones", Required = Required.Always)] public List<InProgressSaveData> InProgressInkstones { get; set; } = new List<InProgressSaveData>();
        [JsonProperty("finishedInkstones", Required = Required.Always)] public List<FinishedSaveData> FinishedInkstones { get; set; } = new List<FinishedSaveData>();
    }
    private sealed class StoneSaveData
    {
        [JsonProperty("stoneId", Required = Required.Always)] public string StoneId { get; set; }
        [JsonProperty("rawStoneContentId", Required = Required.Default)] public string RawStoneContentId { get; set; }
        [JsonProperty("shapeId", Required = Required.Always)] public string ShapeId { get; set; }
        [JsonProperty("materialId", Required = Required.Always)] public string MaterialId { get; set; }
        [JsonProperty("gradeId", Required = Required.Always)] public string GradeId { get; set; }
        [JsonProperty("baseScore", Required = Required.Always)] public int BaseScore { get; set; }
    }
    private sealed class ProcessScoreSaveData
    {
        [JsonProperty("stage", Required = Required.Always)] public int Stage { get; set; }
        [JsonProperty("score", Required = Required.Always)] public int Score { get; set; }
    }
    private sealed class InProgressSaveData
    {
        [JsonProperty("productionId", Required = Required.Always)] public string ProductionId { get; set; }
        [JsonProperty("sourceStone", Required = Required.Always)] public StoneSaveData SourceStone { get; set; }
        [JsonProperty("designId", Required = Required.Always)] public string DesignId { get; set; }
        [JsonProperty("currentStage", Required = Required.Always)] public int CurrentStage { get; set; }
        [JsonProperty("processScores", Required = Required.Always)] public List<ProcessScoreSaveData> ProcessScores { get; set; }
    }
    private sealed class FinishedSaveData
    {
        [JsonProperty("inkstoneId", Required = Required.Always)] public string InkstoneId { get; set; }
        [JsonProperty("sourceStone", Required = Required.Always)] public StoneSaveData SourceStone { get; set; }
        [JsonProperty("designId", Required = Required.Always)] public string DesignId { get; set; }
        [JsonProperty("processScores", Required = Required.Always)] public List<ProcessScoreSaveData> ProcessScores { get; set; }
        [JsonProperty("totalScore", Required = Required.Always)] public int TotalScore { get; set; }
        [JsonProperty("quality", Required = Required.Default)] public int Quality { get; set; }
        [JsonProperty("value", Required = Required.Default)] public int Value { get; set; }
    }
}
}
