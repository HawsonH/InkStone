using System;
using InkStone.SceneModules.Quarry.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Quarry.Tests
{

public sealed class QuarryContractsTests
{
    [Test]
    public void Request_RejectsNegativeStamina()
    {
        Assert.That(() => new QuarryRequest(-1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void SuccessfulResult_ContainsStoneAndConsumedStamina()
    {
        var stone = new Stone(StoneShape.Rectangular, StoneMaterial.DuanStone, StoneGrade.Common);

        var result = QuarryResult.Succeeded(stone, QuarryRules.StaminaCost);

        Assert.That(result.Outcome, Is.EqualTo(QuarryOutcome.Succeeded));
        Assert.That(result.Stone, Is.SameAs(stone));
        Assert.That(result.ConsumedStamina, Is.EqualTo(1));
    }

    [TestCase(QuarryOutcome.Cancelled)]
    [TestCase(QuarryOutcome.InsufficientStamina)]
    public void NonSuccessfulResult_DoesNotContainAStoneOrConsumeStamina(QuarryOutcome outcome)
    {
        var result = outcome == QuarryOutcome.Cancelled
            ? QuarryResult.Cancelled()
            : QuarryResult.InsufficientStamina();

        Assert.That(result.Outcome, Is.EqualTo(outcome));
        Assert.That(result.Stone, Is.Null);
        Assert.That(result.ConsumedStamina, Is.Zero);
    }
}
}
