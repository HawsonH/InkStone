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
    {
        InkstoneId = ContractGuards.RequireId(inkstoneId, nameof(inkstoneId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireId(designId, nameof(designId));
        _processScores = ContractGuards.CopyScores(processScores, nameof(processScores));
        if (totalScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalScore), "端砚总分不能小于零。");
        }

        TotalScore = totalScore;
    }

    public string InkstoneId { get; }

    public StoneData SourceStone { get; }

    /// <summary>设计场景根据玩家所选部件匹配出的完整设计方案 ID。</summary>
    public string DesignId { get; }

    public IReadOnlyList<ProcessScore> ProcessScores => _processScores;

    public int TotalScore { get; }
}
}