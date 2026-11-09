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
        int totalScore,
        string qualityDisplayName,
        int value,
        string feedbackMessage = null)
    {
        ProductionId = ContractGuards.RequireText(productionId, nameof(productionId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DesignDisplayName = ContractGuards.RequireText(designDisplayName, nameof(designDisplayName));
        _processScores = ContractGuards.CopyNotNull(processScores, nameof(processScores));
        if (totalScore < 0 || totalScore > 100) throw new ArgumentOutOfRangeException(nameof(totalScore));
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        TotalScore = totalScore;
        QualityDisplayName = ContractGuards.RequireText(qualityDisplayName, nameof(qualityDisplayName));
        Value = value;
        FeedbackMessage = ContractGuards.OptionalText(feedbackMessage);
    }

    public string ProductionId { get; }
    public StoneSnapshot SourceStone { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
    public IReadOnlyList<ProcessScoreSnapshot> ProcessScores => _processScores;
    public int TotalScore { get; }
    public string QualityDisplayName { get; }
    public int Value { get; }
    public string FeedbackMessage { get; }
}

public enum SettlementOutcome { Confirmed, Cancelled }

public sealed class SettlementResult : SceneResult
{
    private SettlementResult(SettlementOutcome outcome) => Outcome = outcome;
    public SettlementOutcome Outcome { get; }
    public static SettlementResult Confirmed() => new SettlementResult(SettlementOutcome.Confirmed);
    public static SettlementResult Cancelled() => new SettlementResult(SettlementOutcome.Cancelled);
}
}
