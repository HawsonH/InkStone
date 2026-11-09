using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Design.Contracts
{
public static class DesignSceneId
{
    public static readonly SceneId Value = new SceneId("module.design");
}

public sealed class DesignRequest : SceneRequest
{
    private readonly IReadOnlyList<DesignOptionSnapshot> _availableDesigns;

    public DesignRequest(StoneSnapshot stone, IEnumerable<DesignOptionSnapshot> availableDesigns)
    {
        Stone = stone ?? throw new ArgumentNullException(nameof(stone));
        _availableDesigns = ContractGuards.CopyNotNull(availableDesigns, nameof(availableDesigns));
        if (_availableDesigns.Count == 0)
        {
            throw new ArgumentException("设计场景至少需要一个可选方案。", nameof(availableDesigns));
        }
    }

    public StoneSnapshot Stone { get; }
    public IReadOnlyList<DesignOptionSnapshot> AvailableDesigns => _availableDesigns;
}

public enum DesignOutcome
{
    Confirmed,
    Cancelled
}

public sealed class DesignResult : SceneResult
{
    private DesignResult(DesignOutcome outcome, string designId, int score)
    {
        Outcome = outcome;
        DesignId = designId;
        Score = score;
    }

    public DesignOutcome Outcome { get; }
    public string DesignId { get; }
    public int Score { get; }

    public static DesignResult Confirmed(string designId, int score)
    {
        ContractGuards.EnsureScore(score, nameof(score));
        return new DesignResult(
            DesignOutcome.Confirmed,
            ContractGuards.RequireText(designId, nameof(designId)),
            score);
    }

    public static DesignResult Cancelled() => new DesignResult(DesignOutcome.Cancelled, null, 0);
}
}