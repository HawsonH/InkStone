using System;

namespace InkStone.SceneModules.Shop.Contracts
{

/// <summary>
/// Immutable, Shop-owned snapshot of a completed inkstone offered for sale.
/// The suggested sale price is supplied by the caller and is not calculated by this module.
/// </summary>
public sealed class ShopFinishedInkstoneSnapshot
{
    public ShopFinishedInkstoneSnapshot(
        string id,
        string displayName,
        string routeId,
        string routeDisplayName,
        int totalScore,
        int salePrice,
        string currencyDisplayName)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        RouteId = RequireText(routeId, nameof(routeId));
        RouteDisplayName = RequireText(routeDisplayName, nameof(routeDisplayName));
        if (totalScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalScore), totalScore, "Total score cannot be negative.");
        }

        if (salePrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(salePrice), salePrice, "A sale price must be positive.");
        }

        TotalScore = totalScore;
        SalePrice = salePrice;
        CurrencyDisplayName = RequireText(currencyDisplayName, nameof(currencyDisplayName));
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string RouteId { get; }
    public string RouteDisplayName { get; }
    public int TotalScore { get; }
    public int SalePrice { get; }
    public string CurrencyDisplayName { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A required value cannot be null, empty, or whitespace.", parameterName);
        }

        return value.Trim();
    }
}
}