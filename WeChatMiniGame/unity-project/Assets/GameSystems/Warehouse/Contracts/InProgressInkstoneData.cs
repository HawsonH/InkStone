using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 尚未完成结算的一方端砚。该数据足以在下次启动后继续制作流程。
/// </summary>
public sealed class InProgressInkstoneData
{
    private readonly IReadOnlyList<ProcessScore> _processScores;

    public InProgressInkstoneData(
        string productionId,
        StoneData sourceStone,
        string designId,
        ProductionStage currentStage,
        IEnumerable<ProcessScore> processScores)
    {
        ProductionId = ContractGuards.RequireId(productionId, nameof(productionId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireId(designId, nameof(designId));
        ContractGuards.EnsureDefinedStage(currentStage, nameof(currentStage));
        CurrentStage = currentStage;
        _processScores = ContractGuards.CopyScores(processScores, nameof(processScores));
    }

    /// <summary>本次制作流程的稳定 ID。</summary>
    public string ProductionId { get; }

    /// <summary>从仓库取出的完整来源石头数据。</summary>
    public StoneData SourceStone { get; }

    /// <summary>设计场景根据玩家所选部件匹配出的完整设计方案 ID。</summary>
    public string DesignId { get; }

    /// <summary>恢复制作时应继续进入的工序阶段。</summary>
    public ProductionStage CurrentStage { get; }

    /// <summary>此前已经完成的工序分数。</summary>
    public IReadOnlyList<ProcessScore> ProcessScores => _processScores;
}
}