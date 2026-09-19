using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InkStone.SceneModules.Shop.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Shop.Tests
{

public sealed class ShopContractTests
{
    [Test]
    public void ContractProperties_AreReadOnly()
    {
        foreach (var type in new[] { typeof(ShopFinishedInkstoneSnapshot), typeof(ShopRequest), typeof(ShopResult) })
        {
            Assert.That(type.GetProperties(BindingFlags.Public | BindingFlags.Instance).All(property =>
                property.CanRead && property.SetMethod == null), Is.True, type.FullName);
        }
    }

    [Test]
    public void FinishedInkstone_TrimsAllStrings()
    {
        var inkstone = new ShopFinishedInkstoneSnapshot(" id ", " name ", " route ", " route name ", 0, 1, " coin ");
        Assert.That(new[]
        {
            inkstone.Id, inkstone.DisplayName, inkstone.RouteId,
            inkstone.RouteDisplayName, inkstone.CurrencyDisplayName
        }, Is.EqualTo(new[] { "id", "name", "route", "route name", "coin" }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void FinishedInkstone_RejectsInvalidRequiredStrings(string? value)
    {
        Assert.Throws<ArgumentException>(() => new ShopFinishedInkstoneSnapshot(value!, "name", "route", "route name", 0, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new ShopFinishedInkstoneSnapshot("id", value!, "route", "route name", 0, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new ShopFinishedInkstoneSnapshot("id", "name", value!, "route name", 0, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new ShopFinishedInkstoneSnapshot("id", "name", "route", value!, 0, 1, "coin"));
        Assert.Throws<ArgumentException>(() => new ShopFinishedInkstoneSnapshot("id", "name", "route", "route name", 0, 1, value!));
    }

    [Test]
    public void FinishedInkstone_ValidatesScoreAndSalePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Inkstone(totalScore: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Inkstone(salePrice: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Inkstone(salePrice: -1));
    }

    [Test]
    public void Request_SupportsEmptyListAndRejectsNullSourcesOrEntries()
    {
        Assert.That(new ShopRequest(Array.Empty<ShopFinishedInkstoneSnapshot>()).SellableFinishedInkstones, Is.Empty);
        Assert.Throws<ArgumentNullException>(() => new ShopRequest(null!));
        Assert.Throws<ArgumentException>(() => new ShopRequest(new ShopFinishedInkstoneSnapshot[] { null! }));
    }

    [Test]
    public void Request_DefensivelyCopiesSellableFinishedInkstones()
    {
        var inkstones = new List<ShopFinishedInkstoneSnapshot> { Inkstone() };
        var request = new ShopRequest(inkstones);
        inkstones.Clear();
        Assert.That(request.SellableFinishedInkstones, Has.Count.EqualTo(1));
        Assert.That(request.SellableFinishedInkstones, Is.Not.InstanceOf<List<ShopFinishedInkstoneSnapshot>>());
    }

    [Test]
    public void SceneIdAndOutcome_AreExact()
    {
        Assert.That(ShopSceneId.Value.Value, Is.EqualTo("module.shop"));
        Assert.That(Enum.GetNames(typeof(ShopOutcome)), Is.EqualTo(new[] { "SaleRequested", "Cancelled" }));
    }

    [Test]
    public void SaleRequested_CarriesSelectedInkstoneSalePriceAndCurrencyName()
    {
        var inkstone = Inkstone(salePrice: 42);
        var result = ShopResult.SaleRequested(inkstone);
        Assert.That(result.Outcome, Is.EqualTo(ShopOutcome.SaleRequested));
        Assert.That(result.SelectedInkstone, Is.SameAs(inkstone));
        Assert.That(result.SalePrice, Is.EqualTo(42));
        Assert.That(result.CurrencyDisplayName, Is.EqualTo("coin"));
        Assert.Throws<ArgumentNullException>(() => ShopResult.SaleRequested(null!));
    }

    [Test]
    public void Cancelled_CarriesNoSaleData()
    {
        var result = ShopResult.Cancelled();
        Assert.That(result.Outcome, Is.EqualTo(ShopOutcome.Cancelled));
        Assert.That(result.SelectedInkstone, Is.Null);
        Assert.That(result.SalePrice, Is.Null);
        Assert.That(result.CurrencyDisplayName, Is.Null);
    }

    private static ShopFinishedInkstoneSnapshot Inkstone(int totalScore = 100, int salePrice = 1) =>
        new("id", "name", "route", "route name", totalScore, salePrice, "coin");
}
}