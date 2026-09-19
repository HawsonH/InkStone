using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Quarry.Contracts
{

public sealed class QuarryRequest : SceneRequest
{
    public QuarryRequest(int currentStamina)
    {
        if (currentStamina < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentStamina),
                "Current stamina cannot be negative.");
        }

        CurrentStamina = currentStamina;
    }

    public int CurrentStamina { get; }
}
}
