using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Carving.Contracts
{

public enum CarvingOutcome
{
    Succeeded,
    Cancelled
}

public sealed class CarvingResult : SceneResult
{
    private CarvingResult(CarvingOutcome outcome, int? score)
    {
        Outcome = outcome;
        Score = score;
    }

    public CarvingOutcome Outcome { get; }

    public int? Score { get; }

    public static CarvingResult Succeeded(int score)
    {
        if (score < 0 || score > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, "A carving score must be between 0 and 100.");
        }

        return new CarvingResult(CarvingOutcome.Succeeded, score);
    }

    public static CarvingResult Cancelled() =>
        new(CarvingOutcome.Cancelled, null);
}
}