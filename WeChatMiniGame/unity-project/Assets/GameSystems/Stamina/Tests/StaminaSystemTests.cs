using System;
using InkStone.GameSystems.Stamina.Contracts;
using InkStone.GameSystems.Stamina.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.Stamina.Tests
{

/// <summary>验证体力消耗、恢复、上限与快照恢复规则。</summary>
public sealed class StaminaSystemTests
{
    [Test]
    public void Constructor_UsesMaximumAsDefaultCurrentValue()
    {
        var system = new StaminaSystem(20);

        Assert.That(system.CaptureSnapshot(), Is.EqualTo(new StaminaSnapshot(20, 20)));
    }

    [Test]
    public void TryConsume_WhenEnoughStamina_DecreasesCurrentValue()
    {
        var system = new StaminaSystem(20, 8);

        var succeeded = system.TryConsume(3);

        Assert.That(succeeded, Is.True);
        Assert.That(system.Current, Is.EqualTo(5));
    }

    [Test]
    public void TryConsume_WhenStaminaIsInsufficient_KeepsState()
    {
        var system = new StaminaSystem(20, 2);

        var succeeded = system.TryConsume(3);

        Assert.That(succeeded, Is.False);
        Assert.That(system.Current, Is.EqualTo(2));
    }

    [Test]
    public void Recover_ClampsCurrentValueToMaximum()
    {
        var system = new StaminaSystem(20, 18);

        system.Recover(int.MaxValue);

        Assert.That(system.Current, Is.EqualTo(20));
    }

    [Test]
    public void SetMaximum_WhenLowered_ClampsCurrentValue()
    {
        var system = new StaminaSystem(20, 15);

        system.SetMaximum(10);

        Assert.That(system.CaptureSnapshot(), Is.EqualTo(new StaminaSnapshot(10, 10)));
    }

    [Test]
    public void Restore_ReplacesCurrentAndMaximumValues()
    {
        var system = new StaminaSystem(10);

        system.Restore(new StaminaSnapshot(4, 30));

        Assert.That(system.CaptureSnapshot(), Is.EqualTo(new StaminaSnapshot(4, 30)));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void TryConsume_RejectsNonPositiveAmount(int amount)
    {
        var system = new StaminaSystem(10);

        Assert.That(() => system.TryConsume(amount), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
}