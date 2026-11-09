using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Carving.Contracts
{
public static class CarvingSceneId
{
    public static readonly SceneId Value = new SceneId("module.carving");
}

public sealed class CarvingRequest : SceneRequest
{
    public CarvingRequest(
        string productionId,
        StoneSnapshot sourceStone,
        string designId,
        string designDisplayName)
    {
        ProductionId = ContractGuards.RequireText(productionId, nameof(productionId));
        SourceStone = sourceStone ?? throw new System.ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DesignDisplayName = ContractGuards.RequireText(designDisplayName, nameof(designDisplayName));
    }

    public string ProductionId { get; }
    public StoneSnapshot SourceStone { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
}

public enum CarvingOutcome
{
    Succeeded,
    Cancelled
}

public sealed class CarvingResult : SceneResult
{
    private CarvingResult(CarvingOutcome outcome, int score)
    {
        Outcome = outcome;
        Score = score;
    }

    public CarvingOutcome Outcome { get; }
    public int Score { get; }

    public static CarvingResult Succeeded(int score)
    {
        ContractGuards.EnsureScore(score, nameof(score));
        return new CarvingResult(CarvingOutcome.Succeeded, score);
    }

    public static CarvingResult Cancelled() => new CarvingResult(CarvingOutcome.Cancelled, 0);
}
}