using System;
using System.Collections.Generic;

namespace InkStone.SceneModules.Carving
{

/// <summary>
/// Owns all scoring and completion rules for one carving session.
/// </summary>
public sealed class CarvingScoreRules
{
    public const int MaximumScore = 100;

    private readonly HashSet<CarvingOperation> _completedOperations = new();

    public int Score { get; private set; }

    public bool CanFinish => _completedOperations.Count == 3;

    public bool IsCompleted(CarvingOperation operation)
    {
        ValidateOperation(operation);
        return _completedOperations.Contains(operation);
    }

    public bool TryApply(CarvingOperation operation)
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

    private static int GetPoints(CarvingOperation operation)
    {
        return operation switch
        {
            CarvingOperation.OutlineCarving => 30,
            CarvingOperation.DetailCarving => 40,
            CarvingOperation.PolishEdges => 30,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown carving operation.")
        };
    }

    private static void ValidateOperation(CarvingOperation operation)
    {
        _ = GetPoints(operation);
    }
}
}