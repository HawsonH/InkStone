using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Quarry.Contracts
{

public enum QuarryOutcome
{
    Succeeded,
    Cancelled,
    InsufficientStamina
}

public sealed class QuarryResult : SceneResult
{
    private QuarryResult(QuarryOutcome outcome, Stone? stone, int consumedStamina)
    {
        Outcome = outcome;
        Stone = stone;
        ConsumedStamina = consumedStamina;
    }

    public QuarryOutcome Outcome { get; }

    public Stone? Stone { get; }

    public int ConsumedStamina { get; }

    public static QuarryResult Succeeded(Stone stone, int consumedStamina)
    {
        if (stone == null)
        {
            throw new ArgumentNullException(nameof(stone));
        }

        if (consumedStamina <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(consumedStamina),
                "Consumed stamina must be positive for a successful quarry result.");
        }

        return new QuarryResult(QuarryOutcome.Succeeded, stone, consumedStamina);
    }

    public static QuarryResult Cancelled() =>
        new(QuarryOutcome.Cancelled, null, 0);

    public static QuarryResult InsufficientStamina() =>
        new(QuarryOutcome.InsufficientStamina, null, 0);
}
}
