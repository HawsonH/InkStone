using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Shop.Contracts
{

public sealed class ShopResult : SceneResult
{
    private ShopResult(
        ShopOutcome outcome,
        ShopFinishedInkstoneSnapshot? selectedInkstone,
        int? salePrice,
        string? currencyDisplayName)
    {
        Outcome = outcome;
        SelectedInkstone = selectedInkstone;
        SalePrice = salePrice;
        CurrencyDisplayName = currencyDisplayName;
    }

    public ShopOutcome Outcome { get; }
    public ShopFinishedInkstoneSnapshot? SelectedInkstone { get; }
    public int? SalePrice { get; }
    public string? CurrencyDisplayName { get; }

    /// <summary>
    /// Creates an intent requesting that future global systems validate and perform the sale.
    /// This does not mean that the inkstone has already been sold.
    /// </summary>
    public static ShopResult SaleRequested(ShopFinishedInkstoneSnapshot inkstone)
    {
        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        return new ShopResult(
            ShopOutcome.SaleRequested,
            inkstone,
            inkstone.SalePrice,
            inkstone.CurrencyDisplayName);
    }

    public static ShopResult Cancelled() => new(ShopOutcome.Cancelled, null, null, null);
}
}