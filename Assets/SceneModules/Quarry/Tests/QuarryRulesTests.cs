using InkStone.SceneModules.Quarry.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Quarry.Tests
{

public sealed class QuarryRulesTests
{
    private QuarryRules _rules = null!;

    [SetUp]
    public void SetUp()
    {
        _rules = new QuarryRules();
    }

    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void CanQuarry_UsesTheDeclaredStaminaCost(int stamina, bool expected)
    {
        Assert.That(_rules.CanQuarry(stamina), Is.EqualTo(expected));
    }

    [Test]
    public void CreateStone_ReturnsTheInitialPlannedStoneClassification()
    {
        var stone = _rules.CreateStone();

        Assert.That(stone.Shape, Is.EqualTo(StoneShape.Rectangular));
        Assert.That(stone.Material, Is.EqualTo(StoneMaterial.DuanStone));
        Assert.That(stone.Grade, Is.EqualTo(StoneGrade.Common));
    }
}
}
