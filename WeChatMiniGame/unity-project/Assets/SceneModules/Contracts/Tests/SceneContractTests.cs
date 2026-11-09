using System;
using System.Collections.Generic;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Order.Contracts;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Shop.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Contracts.Tests
{
public sealed class SceneContractTests
{
    [Test]
    public void MapResult_ProvidesSelectedLocationForFlowValidation()
    {
        var result = MapResult.TravelRequested(" location.mine ");

        Assert.That(result.Outcome, Is.EqualTo(MapOutcome.TravelRequested));
        Assert.That(result.LocationId, Is.EqualTo("location.mine"));
    }

    [Test]
    public void PolishingWaxingResult_WhenResumingWaxing_DoesNotReplacePolishingScore()
    {
        var result = PolishingWaxingResult.CompletedWaxing(76);

        Assert.That(result.PolishingScore, Is.Null);
        Assert.That(result.WaxingScore, Is.EqualTo(76));
    }

    [Test]
    public void PolishingWaxingResult_AfterPolishing_OnlyContainsPolishingScore()
    {
        var result = PolishingWaxingResult.CompletedPolishing(82);
        Assert.That(result.PolishingScore, Is.EqualTo(82));
        Assert.That(result.WaxingScore, Is.Null);
    }

    [Test]
    public void QuarryRequest_ExposesWhetherTheConfiguredCostCanBePaid()
    {
        var request = new QuarryRequest(
            "location.mine",
            "矿山",
            "material.duan",
            "端石",
            currentStamina: 7,
            staminaCost: 3);

        Assert.That(request.CurrentStamina, Is.EqualTo(7));
        Assert.That(request.StaminaCost, Is.EqualTo(3));
        Assert.That(request.CanStart, Is.True);
    }

    [Test]
    public void QuarriedStoneSnapshot_KeepsArtContentIdentitySeparateFromItemIdentity()
    {
        var stone = new QuarriedStoneSnapshot(
            "raw-stone.duan.rectangle.001",
            "shape.rectangle",
            "长方形",
            "material.duan",
            "端石",
            "grade.common",
            "普通",
            10);

        Assert.That(stone.RawStoneContentId, Is.EqualTo("raw-stone.duan.rectangle.001"));
    }

    [Test]
    public void PolishingWaxingRequest_RejectsUnrelatedStartStep()
    {
        Assert.That(
            () => new PolishingWaxingRequest(
                "production-1",
                CreateStone(),
                "design.cloud",
                "云纹砚",
                ProductionStep.Carving,
                Array.Empty<ProcessScoreSnapshot>()),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void ShopItem_SalePriceAlwaysEqualsTotalScore()
    {
        var item = new ShopItemSnapshot(CreateFinishedInkstone(totalScore: 88));

        Assert.That(item.SalePrice, Is.EqualTo(88));
    }

    [Test]
    public void OrderResult_ContainsOnlyStableDeliveryReferences()
    {
        var result = OrderResult.DeliveryRequested(" order-1 ", " inkstone-1 ");

        Assert.That(result.Outcome, Is.EqualTo(OrderOutcome.DeliveryRequested));
        Assert.That(result.OrderId, Is.EqualTo("order-1"));
        Assert.That(result.InkstoneId, Is.EqualTo("inkstone-1"));
    }

    [Test]
    public void OrderResult_SubmitRequested_OnlyCarriesOrderIdentifier()
    {
        var result = OrderResult.SubmitRequested(" order-1 ");

        Assert.That(result.Outcome, Is.EqualTo(OrderOutcome.DeliveryRequested));
        Assert.That(result.OrderId, Is.EqualTo("order-1"));
        Assert.That(result.InkstoneId, Is.Null);
    }

    [Test]
    public void Requests_CopyMutableInputCollections()
    {
        var locations = new List<MapLocationSnapshot>
        {
            new MapLocationSnapshot(
                "location.mine",
                "矿山",
                "端石矿山",
                "material.duan",
                "端石",
                3,
                true)
        };
        var request = new MapRequest(locations, 10);

        locations.Clear();

        Assert.That(request.Locations, Has.Count.EqualTo(1));
    }

    private static StoneSnapshot CreateStone() =>
        new StoneSnapshot(
            "stone-1",
            "一号原石",
            "shape.rectangle",
            "长方形",
            "material.duan",
            "端石",
            "grade.common",
            "普通",
            10);

    private static FinishedInkstoneSnapshot CreateFinishedInkstone(int totalScore) =>
        new FinishedInkstoneSnapshot(
            "inkstone-1",
            "云纹砚",
            CreateStone(),
            "design.cloud",
            "云纹",
            Array.Empty<ProcessScoreSnapshot>(),
            totalScore);
}
}
