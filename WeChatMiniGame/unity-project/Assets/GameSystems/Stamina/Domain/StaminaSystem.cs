using System;
using InkStone.GameSystems.Stamina.Contracts;

namespace InkStone.GameSystems.Stamina.Domain
{

/// <summary>
/// 体力系统的纯 C# 实现，维护“零到上限”这一核心业务不变量。
/// </summary>
public sealed class StaminaSystem : IStaminaSystem
{
    private int _current;
    private int _maximum;

    public StaminaSystem(int maximum, int? initialCurrent = null)
    {
        if (maximum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), "体力上限必须大于零。");
        }

        var current = initialCurrent ?? maximum;
        if (current < 0 || current > maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCurrent), "初始体力必须处于零到体力上限之间。");
        }

        _maximum = maximum;
        _current = current;
    }

    public int Current => _current;

    public int Maximum => _maximum;

    public event Action<StaminaSnapshot> Changed;

    public bool TryConsume(int amount)
    {
        EnsurePositive(amount, nameof(amount));
        if (_current < amount)
        {
            return false;
        }

        _current -= amount;
        NotifyChanged();
        return true;
    }

    public void Recover(int amount)
    {
        EnsurePositive(amount, nameof(amount));
        var recovered = Math.Min((long)_current + amount, _maximum);
        if (_current == recovered)
        {
            return;
        }

        _current = (int)recovered;
        NotifyChanged();
    }

    public void SetMaximum(int maximum)
    {
        if (maximum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), "体力上限必须大于零。");
        }

        var current = Math.Min(_current, maximum);
        if (_maximum == maximum && _current == current)
        {
            return;
        }

        _maximum = maximum;
        _current = current;
        NotifyChanged();
    }

    public StaminaSnapshot CaptureSnapshot() => new StaminaSnapshot(_current, _maximum);

    public void Restore(StaminaSnapshot snapshot)
    {
        if (_current == snapshot.Current && _maximum == snapshot.Maximum)
        {
            return;
        }

        _current = snapshot.Current;
        _maximum = snapshot.Maximum;
        NotifyChanged();
    }

    private static void EnsurePositive(int amount, string parameterName)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "体力变动数量必须大于零。");
        }
    }

    private void NotifyChanged() => Changed?.Invoke(CaptureSnapshot());
}
}