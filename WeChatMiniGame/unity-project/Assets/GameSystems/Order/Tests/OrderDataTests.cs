using System;
using System.Collections.Generic;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.Order.Tests
{

/// <summary>验证订单筛选条件、价格和快照的数据边界。</summary>
public sealed class OrderDataTests
{
    [Test]
    public void OrderData_TrimsStableOrderId()
    {
        var order = new OrderData(" order-1 ", new FinishedInkstoneFilter(), 100);

        Assert.That(order.OrderId, Is.EqualTo("order-1"));
    }

    [Test]
    public void Filter_MatchesAllSpecifiedFieldsAndInclusiveScoreRange()
    {
        var filter = new FinishedInkstoneFilter(
            " shape.round ",
            " material.duan ",
            " grade.fine ",
            " design.cloud ",
            80,
            100);

        Assert.That(filter.ShapeId, Is.EqualTo("shape.round"));
        Assert.That(filter.Matches(CreateInkstone("inkstone-1", 80)), Is.True);
        Assert.That(filter.Matches(CreateInkstone("inkstone-2", 100)), Is.True);
    }

    [Test]
    public void Filter_WhenOptionalFieldsAreAbsent_MatchesAnyInkstone()
    {
        var filter = new FinishedInkstoneFilter();

        Assert.That(filter.Matches(CreateInkstone("inkstone-1", 0)), Is.True);
    }

    [TestCase("shape.square", "material.duan", "grade.fine", "design.cloud", 90)]
    [TestCase("shape.round", "material.other", "grade.fine", "design.cloud", 90)]
    [TestCase("shape.round", "material.duan", "grade.normal", "design.cloud", 90)]
    [TestCase("shape.round", "material.duan", "grade.fine", "design.dragon", 90)]
    [TestCase("shape.round", "material.duan", "grade.fine", "design.cloud", 79)]
    [TestCase("shape.round", "material.duan", "grade.fine", "design.cloud", 96)]
    public void Filter_WhenOneSpecifiedConditionDiffers_DoesNotMatch(
        string shapeId,
        string materialId,
        string gradeId,
        string designId,
        int totalScore)
    {
        var filter = new FinishedInkstoneFilter(
            "shape.round",
            "material.duan",
            "grade.fine",
            "design.cloud",
            80,
            95);
        var inkstone = CreateInkstone(
            "inkstone-1",
            totalScore,
            shapeId,
            materialId,
            gradeId,
            designId);

        Assert.That(filter.Matches(inkstone), Is.False);
    }

    [Test]
    public void Filter_RejectsInvalidScoreRange()
    {
        Assert.That(
            () => new FinishedInkstoneFilter(minimumTotalScore: -1),
            Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(
            () => new FinishedInkstoneFilter(maximumTotalScore: -1),
            Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(
            () => new FinishedInkstoneFilter(minimumTotalScore: 10, maximumTotalScore: 9),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void OrderData_RejectsNonPositivePrice(int price)
    {
        Assert.That(
            () => new OrderData("order-1", new FinishedInkstoneFilter(), price),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void OrderData_RejectsMissingIdOrFilter()
    {
        Assert.That(
            () => new OrderData(" ", new FinishedInkstoneFilter(), 100),
            Throws.TypeOf<ArgumentException>());
        Assert.That(
            () => new OrderData("order-1", null, 100),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void OrderSnapshot_CopiesMutableInputCollection()
    {
        var orders = new List<OrderData> { CreateOrder("order-1") };

        var snapshot = new OrderSnapshot(orders);
        orders.Clear();

        Assert.That(snapshot.Orders.Count, Is.EqualTo(1));
    }

    private static OrderData CreateOrder(string id) =>
        new OrderData(id, new FinishedInkstoneFilter(), 100);

    private static FinishedInkstoneData CreateInkstone(
        string inkstoneId,
        int totalScore,
        string shapeId = "shape.round",
        string materialId = "material.duan",
        string gradeId = "grade.fine",
        string designId = "design.cloud")
    {
        var stone = new StoneData(
            $"stone.{inkstoneId}",
            shapeId,
            materialId,
            gradeId,
            10);
        return new FinishedInkstoneData(
            inkstoneId,
            stone,
            designId,
            Array.Empty<ProcessScore>(),
            totalScore);
    }
}
}
