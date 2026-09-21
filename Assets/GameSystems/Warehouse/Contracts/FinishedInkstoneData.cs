using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>完成全部工序并结算后存放在仓库中的成品端砚。</summary>
public sealed class FinishedInkstoneData
{
    private readonly IReadOnlyList<ProcessScore> _processScores;

    public FinishedInkstoneData(
        string inkstoneId,
        StoneData sourceStone,
        string designId,
        IEnumerable<ProcessScore> processScores,
        int totalScore)
        : this(inkstoneId, sourceStone, designId, processScores,
            new InkstoneSettlementCalculator().FromLegacyScore(totalScore))
    {
    }

    public FinishedInkstoneData(
        string inkstoneId,
        StoneData sourceStone,
        string designId,
        IEnumerable<ProcessScore> processScores,
        InkstoneSettlementQuote settlement)
    {
        InkstoneId = ContractGuards.RequireId(inkstoneId, nameof(inkstoneId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireId(designId, nameof(designId));
        _processScores = ContractGuards.CopyScores(processScores, nameof(processScores));
        TotalScore = settlement.TotalScore;
        Quality = settlement.Quality;
        Value = settlement.Value;
    }

    public string InkstoneId { get; }
    public StoneData SourceStone { get; }
    public string DesignId { get; }
    public IReadOnlyList<ProcessScore> ProcessScores => _processScores;
    public int TotalScore { get; }
    public InkstoneQuality Quality { get; }
    public int Value { get; }
}
}
