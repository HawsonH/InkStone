using System;
using System.Collections.Generic;

namespace InkStone.SceneModules.PolishingWaxing
{

/// <summary>
/// Owns all scoring and completion rules for one polishing and waxing session.
/// </summary>
public sealed class PolishingWaxingScoreRules
{
    public const int MaximumScore = 100;

    private readonly HashSet<PolishingWaxingOperation> _completedOperations = new();

    public int Score { get; private set; }

    public bool CanFinish => _completedOperations.Count == 3;

    public bool IsCompleted(PolishingWaxingOperation operation)
    {
        ValidateOperation(operation);
        return _completedOperations.Contains(operation);
    }

    public bool TryApply(PolishingWaxingOperation operation)
    {
        var points = GetPoints(operation);
        if (!_completedOperations.Add(operation))
        {
            return false;
        }

        Score = Math.Min(MaximumScore, Score + points);
        return true;
    }

    public bool TryFinish(out int score)
    {
        score = Score;
        return CanFinish;
    }

    private static int GetPoints(PolishingWaxingOperation operation)
    {
        return operation switch
        {
            PolishingWaxingOperation.SurfacePolish => 35,
            PolishingWaxingOperation.EdgeRefinement => 30,
            PolishingWaxingOperation.ApplyWax => 35,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown polishing and waxing operation.")
        };
    }

    private static void ValidateOperation(PolishingWaxingOperation operation)
    {
        _ = GetPoints(operation);
    }
}
}