using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Settlement.Contracts
{

public enum SettlementOutcome
{
    Succeeded,
    Cancelled
}

public sealed class SettlementResult : SceneResult
{
    private SettlementResult(SettlementOutcome outcome, FinishedInkstone? finishedInkstone)
    {
        Outcome = outcome;
        FinishedInkstone = finishedInkstone;
    }

    public SettlementOutcome Outcome { get; }

    public FinishedInkstone? FinishedInkstone { get; }

    public static SettlementResult Succeeded(FinishedInkstone finishedInkstone) =>
        new(SettlementOutcome.Succeeded, finishedInkstone ?? throw new ArgumentNullException(nameof(finishedInkstone)));

    public static SettlementResult Cancelled() => new(SettlementOutcome.Cancelled, null);
}
}