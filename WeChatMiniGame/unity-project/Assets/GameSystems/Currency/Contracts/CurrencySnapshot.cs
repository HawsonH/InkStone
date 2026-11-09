using System;

namespace InkStone.GameSystems.Currency.Contracts
{

/// <summary>
/// 可交给未来存档适配器保存的货币业务快照。
/// 快照只描述业务数据，不约束 JSON、文件或云存档等实现方式。
/// </summary>
public readonly struct CurrencySnapshot : IEquatable<CurrencySnapshot>
{
    public CurrencySnapshot(int coins)
    {
        if (coins < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(coins), "铜钱数量不能小于零。");
        }

        Coins = coins;
    }

    /// <summary>当前铜钱数量。</summary>
    public int Coins { get; }

    public bool Equals(CurrencySnapshot other) => Coins == other.Coins;

    public override bool Equals(object obj) => obj is CurrencySnapshot other && Equals(other);

    public override int GetHashCode() => Coins;
}
}