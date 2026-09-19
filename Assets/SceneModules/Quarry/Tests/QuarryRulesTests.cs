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
        Assert.That(_rules.CanQuarry(Request(stamina)), Is.EqualTo(expected));
    }

    [Test]
    public void CreateStone_ReturnsTheInitialPlannedStoneClassification()
    {
        var stone = _rules.CreateStone(Request(1));

        Assert.That(stone.ShapeId, Is.EqualTo("shape.rectangle"));
        Assert.That(stone.MaterialId, Is.EqualTo("material.duan"));
        Assert.That(stone.GradeId, Is.EqualTo("grade.common"));
    }

    private static QuarryRequest Request(int stamina) => new(
        "location.duan-quarry",
        "端溪砚坑",
        "material.duan",
        "端石",
        stamina,
        1);
}
}
