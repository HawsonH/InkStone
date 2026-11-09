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

    public QuarriedStoneSnapshot CreateStone() =>
        new("raw-stone.material.duan.rectangle", "shape.rectangle", "矩形", "material.duan", "端石", "grade.common", "普通石", 12);
}
}
