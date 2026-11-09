using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>集中维护仓库公开数据必须满足的输入约束。</summary>
internal static class ContractGuards
{
    public static string RequireId(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("业务 ID 不能为空。", parameterName);
        }

        return value.Trim();
    }

    public static IReadOnlyList<ProcessScore> CopyScores(
        IEnumerable<ProcessScore> scores,
        string parameterName)
    {
        if (scores == null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var copy = new List<ProcessScore>();
        var stages = new HashSet<ProductionStage>();
        foreach (var score in scores)
        {
            EnsureDefinedStage(score.Stage, parameterName);
            if (!stages.Add(score.Stage))
            {
                throw new ArgumentException($"工序 {score.Stage} 不能拥有多个得分。", parameterName);
            }

            copy.Add(score);
        }

        return copy.AsReadOnly();
    }

    public static void EnsureDefinedStage(ProductionStage stage, string parameterName)
    {
        if (!Enum.IsDefined(typeof(ProductionStage), stage))
        {
            throw new ArgumentOutOfRangeException(parameterName, "工序阶段不是已定义的业务值。");
        }
    }
}
}