using System;
using InkStone.SceneModules.Quarry.Contracts;

namespace InkStone.SceneModules.Quarry
{

public sealed class QuarryRules
{
    public const int StaminaCost = 1;

    public bool CanQuarry(int currentStamina)
    {
        if (currentStamina < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentStamina));
        }

        return currentStamina >= StaminaCost;
    }

    public Stone CreateStone() =>
        new(StoneShape.Rectangular, StoneMaterial.DuanStone, StoneGrade.Common);
}
}
