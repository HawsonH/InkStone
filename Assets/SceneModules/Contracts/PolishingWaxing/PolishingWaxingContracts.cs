using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.PolishingWaxing.Contracts
{
public static class PolishingWaxingSceneId
{
    public static readonly SceneId Value = new SceneId("module.polishing-waxing");
}

public static class PolishingSceneId
{
    public static readonly SceneId Value = new SceneId("module.polishing");
}

public static class WaxingSceneId
{
    public static readonly SceneId Value = new SceneId("module.waxing");
}

public sealed class PolishingWaxingRequest : SceneRequest
{
    private readonly IReadOnlyList<ProcessScoreSnapshot> _completedScores;

    public PolishingWaxingRequest(
        string productionId,
        StoneSnapshot sourceStone,
        string designId,
        string designDisplayName,
        ProductionStep startStep,
        IEnumerable<ProcessScoreSnapshot> completedScores)
    {
        ProductionId = ContractGuards.RequireText(productionId, nameof(productionId));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DesignDisplayName = ContractGuards.RequireText(designDisplayName, nameof(designDisplayName));
        if (startStep != ProductionStep.Polishing && startStep != ProductionStep.Waxing)
        {
            throw new ArgumentOutOfRangeException(nameof(startStep), "组合工序只能从打磨或上蜡开始。");
        }

        StartStep = startStep;
        _completedScores = ContractGuards.CopyNotNull(completedScores, nameof(completedScores));
    }

    public string ProductionId { get; }
    public StoneSnapshot SourceStone { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
    public ProductionStep StartStep { get; }
    public IReadOnlyList<ProcessScoreSnapshot> CompletedScores => _completedScores;
}

public enum PolishingWaxingOutcome
{
    Succeeded,
    Cancelled
}

public sealed class PolishingWaxingResult : SceneResult
{
    private PolishingWaxingResult(
        PolishingWaxingOutcome outcome,
        int? polishingScore,
        int? waxingScore)
    {
        Outcome = outcome;
        PolishingScore = polishingScore;
        WaxingScore = waxingScore;
    }

    public PolishingWaxingOutcome Outcome { get; }
    public int? PolishingScore { get; }
    public int? WaxingScore { get; }

    public static PolishingWaxingResult CompletedBoth(int polishingScore, int waxingScore)
    {
        ContractGuards.EnsureScore(polishingScore, nameof(polishingScore));
        ContractGuards.EnsureScore(waxingScore, nameof(waxingScore));
        return new PolishingWaxingResult(
            PolishingWaxingOutcome.Succeeded,
            polishingScore,
            waxingScore);
    }

    public static PolishingWaxingResult CompletedPolishing(int polishingScore)
    {
        ContractGuards.EnsureScore(polishingScore, nameof(polishingScore));
        return new PolishingWaxingResult(
            PolishingWaxingOutcome.Succeeded, polishingScore, null);
    }

    public static PolishingWaxingResult CompletedWaxing(int waxingScore)
    {
        ContractGuards.EnsureScore(waxingScore, nameof(waxingScore));
        return new PolishingWaxingResult(
            PolishingWaxingOutcome.Succeeded,
            null,
            waxingScore);
    }

    public static PolishingWaxingResult Cancelled() =>
        new PolishingWaxingResult(PolishingWaxingOutcome.Cancelled, null, null);
}
}