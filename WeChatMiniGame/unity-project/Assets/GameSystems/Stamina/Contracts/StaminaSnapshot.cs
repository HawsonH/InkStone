using System;

namespace InkStone.GameSystems.Stamina.Contracts
{

/// <summary>
/// 可供界面读取或未来存档适配器保存的体力业务快照。
/// </summary>
public readonly struct StaminaSnapshot : IEquatable<StaminaSnapshot>
{
    public StaminaSnapshot(int current, int maximum)
    {
        if (maximum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), "体力上限必须大于零。");
        }

        if (current < 0 || current > maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(current), "当前体力必须处于零到体力上限之间。");
        }

        Current = current;
        Maximum = maximum;
    }

    /// <summary>当前可用体力。</summary>
    public int Current { get; }

    /// <summary>当前体力上限。</summary>
    public int Maximum { get; }

    public bool Equals(StaminaSnapshot other) => Current == other.Current && Maximum == other.Maximum;

    public override bool Equals(object obj) => obj is StaminaSnapshot other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            return (Current * 397) ^ Maximum;
        }
    }
}
}