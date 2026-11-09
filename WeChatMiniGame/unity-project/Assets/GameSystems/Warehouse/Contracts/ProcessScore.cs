using System;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>一个已完成工序的业务得分。</summary>
public readonly struct ProcessScore : IEquatable<ProcessScore>
{
    public ProcessScore(ProductionStage stage, int score)
    {
        ContractGuards.EnsureDefinedStage(stage, nameof(stage));
        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "工序得分不能小于零。");
        }

        Stage = stage;
        Score = score;
    }

    public ProductionStage Stage { get; }

    public int Score { get; }

    public bool Equals(ProcessScore other) => Stage == other.Stage && Score == other.Score;

    public override bool Equals(object obj) => obj is ProcessScore other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            return ((int)Stage * 397) ^ Score;
        }
    }
}
}