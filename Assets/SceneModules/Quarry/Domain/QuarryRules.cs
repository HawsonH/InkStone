using System;
using InkStone.SceneModules.Quarry.Contracts;

namespace InkStone.SceneModules.Quarry
{

public sealed class QuarryRules
{
    public bool CanQuarry(QuarryRequest request)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return request.CanStart;
    }

    public QuarriedStoneSnapshot CreateStone(QuarryRequest request)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return new QuarriedStoneSnapshot(
            $"raw-stone.{request.MaterialId}.rectangle",
            "shape.rectangle",
            "长方形",
            request.MaterialId,
            request.MaterialDisplayName,
            "grade.common",
            "普通",
            10);
    }
}
}
