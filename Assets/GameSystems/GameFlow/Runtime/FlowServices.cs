using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.GameFlow.Runtime
{

public interface IFlowEntityIdGenerator
{
    string NewStoneId();
    string NewProductionId();
    string NewFinishedInkstoneId();
}

public sealed class GuidFlowEntityIdGenerator : IFlowEntityIdGenerator
{
    public string NewStoneId() => Create("stone");
    public string NewProductionId() => Create("production");
    public string NewFinishedInkstoneId() => Create("inkstone");

    private static string Create(string prefix) => $"{prefix}.{Guid.NewGuid():N}";
}

public interface IInkstoneScoreCalculator
{
    int CalculateTotal(StoneData sourceStone, IReadOnlyList<ProcessScore> processScores);
}

/// <summary>默认总分规则：原石基础分与每个工序分直接相加。</summary>
public sealed class AdditiveInkstoneScoreCalculator : IInkstoneScoreCalculator
{
    public int CalculateTotal(StoneData sourceStone, IReadOnlyList<ProcessScore> processScores)
    {
        if (sourceStone == null) throw new ArgumentNullException(nameof(sourceStone));
        if (processScores == null) throw new ArgumentNullException(nameof(processScores));
        var total = sourceStone.BaseScore;
        foreach (var score in processScores)
        {
            total = checked(total + score.Score);
        }

        return total;
    }
}
}