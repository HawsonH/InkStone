using System;
using InkStone.GameSystems.Currency.Contracts;
using InkStone.GameSystems.Currency.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.Currency.Tests
{

/// <summary>验证铜钱增减、恢复与边界保护等核心业务规则。</summary>
public sealed class CurrencySystemTests
{
    [Test]
    public void Add_IncreasesCoinsAndPublishesChangedSnapshot()
    {
        var system = new CurrencySystem(10);
        CurrencySnapshot? published = null;
        system.Changed += snapshot => published = snapshot;

        system.Add(5);

        Assert.That(system.Coins, Is.EqualTo(15));
        Assert.That(published, Is.EqualTo(new CurrencySnapshot(15)));
    }

    [Test]
    public void TrySpend_WhenBalanceIsInsufficient_DoesNotChangeState()
    {
        var system = new CurrencySystem(4);
        var changeCount = 0;
        system.Changed += _ => changeCount++;

        var succeeded = system.TrySpend(5);

        Assert.That(succeeded, Is.False);
        Assert.That(system.Coins, Is.EqualTo(4));
        Assert.That(changeCount, Is.Zero);
    }

    [Test]
    public void Restore_ReplacesCurrentBusinessState()
    {
        var system = new CurrencySystem(100);

        system.Restore(new CurrencySnapshot(8));

        Assert.That(system.CaptureSnapshot(), Is.EqualTo(new CurrencySnapshot(8)));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Add_RejectsNonPositiveAmount(int amount)
    {
        var system = new CurrencySystem();

        Assert.That(() => system.Add(amount), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Add_RejectsIntegerOverflowWithoutChangingState()
    {
        var system = new CurrencySystem(int.MaxValue);

        Assert.That(() => system.Add(1), Throws.TypeOf<OverflowException>());
        Assert.That(system.Coins, Is.EqualTo(int.MaxValue));
    }
}
}