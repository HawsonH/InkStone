using System;

namespace InkStone.SceneModules.Settlement.Contracts
{

/// <summary>
/// Immutable, module-owned score for one completed production process.
/// </summary>
public sealed class SettlementProcessScoreSnapshot
{
    public SettlementProcessScoreSnapshot(string processName, int score)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            throw new ArgumentException("A process name cannot be empty.", nameof(processName));
        }

        if (score < 0 || score > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, "A process score must be between 0 and 100.");
        }

        ProcessName = processName.Trim();
        Score = score;
    }

    public string ProcessName { get; }

    public int Score { get; }
}
}