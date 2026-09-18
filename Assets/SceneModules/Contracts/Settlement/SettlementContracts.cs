using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Settlement.Contracts
{
public static class SettlementSceneId
{
    public static readonly SceneId Value = new SceneId("module.settlement");
}

public sealed class SettlementRequest : SceneRequest
{
    private readonly IReadOnlyList<ProcessScoreSnapshot> _processScores;

    public SettlementRequest(
        string productionId,
        StoneSnapshot sourceStone,
        string designId,
        string designDisplayName,
        IEnumerable<ProcessScoreSnapshot> processScores,
        int totalScore)
    {
        ProductionId = ContractGuards.RequireText(productionId, nameof(productionId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DesignDisplayName = ContractGuards.RequireText(designDisplayName, nameof(designDisplayName));
        _processScores = ContractGuards.CopyNotNull(processScores, nameof(processScores));
        ContractGuards.EnsureNonNegative(totalScore, nameof(totalScore));
        TotalScore = totalScore;
    }

    public string ProductionId { get; }
    public StoneSnapshot SourceStone { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
    public IReadOnlyList<ProcessScoreSnapshot> ProcessScores => _processScores;
    public int TotalScore { get; }
}

public enum SettlementOutcome
{
    Confirmed,
    Cancelled
}

public sealed class SettlementResult : SceneResult
{
    private SettlementResult(SettlementOutcome outcome) => Outcome = outcome;

    public SettlementOutcome Outcome { get; }

    public static SettlementResult Confirmed() => new SettlementResult(SettlementOutcome.Confirmed);
    public static SettlementResult Cancelled() => new SettlementResult(SettlementOutcome.Cancelled);
}
}