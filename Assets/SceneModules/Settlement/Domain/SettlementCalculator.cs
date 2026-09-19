using System;
using InkStone.SceneModules.Settlement.Contracts;

namespace InkStone.SceneModules.Settlement
{

/// <summary>
/// Pure settlement rule: stone base score plus every process score.
/// </summary>
public static class SettlementCalculator
{
    public static FinishedInkstone Settle(SettlementRequest request, string finishedInkstoneId)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var totalScore = request.StoneBaseScore;
        checked
        {
            foreach (var processScore in request.ProcessScores)
            {
                totalScore += processScore.Score;
            }
        }

        return new FinishedInkstone(
            finishedInkstoneId,
            request.RouteDisplayName,
            request.RouteId,
            request.RouteDisplayName,
            request.StoneBaseScore,
            request.ProcessScores,
            totalScore);
    }
}
}