using System;
using InkStone.GameSystems.Currency.Contracts;

namespace InkStone.GameSystems.Currency.Domain
{

/// <summary>
/// 货币系统的纯 C# 实现，不依赖 Unity 生命周期或具体场景。
/// </summary>
public sealed class CurrencySystem : ICurrencySystem
{
    private int _coins;

    public CurrencySystem(int initialCoins = 0)
    {
        if (initialCoins < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCoins), "初始铜钱数量不能小于零。");
        }

        _coins = initialCoins;
    }

    public int Coins => _coins;

    public event Action<CurrencySnapshot> Changed;

    public void Add(int amount)
    {
        EnsurePositive(amount, nameof(amount));

        // checked 明确阻止溢出后余额回绕成负数。
        _coins = checked(_coins + amount);
        NotifyChanged();
    }

    public bool TrySpend(int amount)
    {
        EnsurePositive(amount, nameof(amount));
        if (_coins < amount)
        {
            return false;
        }

        _coins -= amount;
        NotifyChanged();
        return true;
    }

    public CurrencySnapshot CaptureSnapshot() => new CurrencySnapshot(_coins);

    public void Restore(CurrencySnapshot snapshot)
    {
        if (_coins == snapshot.Coins)
        {
            return;
        }

        _coins = snapshot.Coins;
        NotifyChanged();
    }

    private static void EnsurePositive(int amount, string parameterName)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "货币变动数量必须大于零。");
        }
    }

    private void NotifyChanged() => Changed?.Invoke(CaptureSnapshot());
}
}