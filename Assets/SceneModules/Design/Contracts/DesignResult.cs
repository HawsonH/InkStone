using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Design.Contracts
{

public enum DesignOutcome
{
    Succeeded,
    Cancelled
}

public sealed class DesignResult : SceneResult
{
    private DesignResult(DesignOutcome outcome, DesignRoute? route)
    {
        Outcome = outcome;
        Route = route;
    }

    public DesignOutcome Outcome { get; }

    public DesignRoute? Route { get; }

    public static DesignResult Succeeded(DesignRoute route) =>
        new(DesignOutcome.Succeeded, route ?? throw new ArgumentNullException(nameof(route)));

    public static DesignResult Cancelled() =>
        new(DesignOutcome.Cancelled, null);
}
}