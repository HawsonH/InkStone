using System;
using InkStone.SceneModules.Settlement.Contracts;

namespace InkStone.SceneModules.Settlement
{

/// <summary>
/// Pure settlement rule: stone base score plus every process score.
/// </summary>
public static class SettlementCalculator
{
    public static int CalculateTotal(SettlementRequest request)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var totalScore = request.SourceStone.BaseScore;
        checked
        {
            foreach (var processScore in request.ProcessScores)
            {
                totalScore += processScore.Score;
            }
        }

        return totalScore;
    }
}
}