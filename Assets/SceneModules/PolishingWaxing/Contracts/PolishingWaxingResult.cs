using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.PolishingWaxing.Contracts
{

public enum PolishingWaxingOutcome
{
    Succeeded,
    Cancelled
}

public sealed class PolishingWaxingResult : SceneResult
{
    private PolishingWaxingResult(PolishingWaxingOutcome outcome, int? score)
    {
        Outcome = outcome;
        Score = score;
    }

    public PolishingWaxingOutcome Outcome { get; }

    public int? Score { get; }

    public static PolishingWaxingResult Succeeded(int score)
    {
        if (score < 0 || score > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, "A polishing and waxing score must be between 0 and 100.");
        }

        return new PolishingWaxingResult(PolishingWaxingOutcome.Succeeded, score);
    }

    public static PolishingWaxingResult Cancelled() =>
        new(PolishingWaxingOutcome.Cancelled, null);
}
}