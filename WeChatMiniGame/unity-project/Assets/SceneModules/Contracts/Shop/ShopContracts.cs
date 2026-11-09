using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Shop.Contracts
{
public static class ShopSceneId
{
    public static readonly SceneId Value = new SceneId("module.shop");
}

public sealed class ShopItemSnapshot
{
    public ShopItemSnapshot(FinishedInkstoneSnapshot inkstone)
    {
        Inkstone = inkstone ?? throw new System.ArgumentNullException(nameof(inkstone));
        if (inkstone.TotalScore <= 0)
        {
            throw new System.ArgumentException("总分为零的成品不能出售。", nameof(inkstone));
        }
    }

    public FinishedInkstoneSnapshot Inkstone { get; }
    public int SalePrice => Inkstone.Value;
}

public sealed class ShopRequest : SceneRequest
{
    private readonly IReadOnlyList<ShopItemSnapshot> _sellableInkstones;

    public ShopRequest(
        IEnumerable<ShopItemSnapshot> sellableInkstones,
        int currentCoins,
        int currentStamina = 0,
        int maximumStamina = 1,
        string feedbackMessage = null)
    {
        _sellableInkstones = ContractGuards.CopyNotNull(sellableInkstones, nameof(sellableInkstones));
        ContractGuards.EnsureNonNegative(currentCoins, nameof(currentCoins));
        ContractGuards.EnsureNonNegative(currentStamina, nameof(currentStamina));
        if (maximumStamina <= 0 || currentStamina > maximumStamina)
        {
            throw new System.ArgumentOutOfRangeException(nameof(maximumStamina));
        }
        CurrentCoins = currentCoins;
        CurrentStamina = currentStamina;
        MaximumStamina = maximumStamina;
        FeedbackMessage = ContractGuards.OptionalText(feedbackMessage);
    }

    public IReadOnlyList<ShopItemSnapshot> SellableInkstones => _sellableInkstones;
    public int CurrentCoins { get; }
    public int CurrentStamina { get; }
    public int MaximumStamina { get; }
    public string FeedbackMessage { get; }
}

public enum ShopOutcome
{
    SaleRequested,
    Cancelled
}

public sealed class ShopResult : SceneResult
{
    private ShopResult(ShopOutcome outcome, string inkstoneId)
    {
        Outcome = outcome;
        InkstoneId = inkstoneId;
    }

    public ShopOutcome Outcome { get; }
    public string InkstoneId { get; }

    public static ShopResult SaleRequested(string inkstoneId) =>
        new ShopResult(
            ShopOutcome.SaleRequested,
            ContractGuards.RequireText(inkstoneId, nameof(inkstoneId)));

    public static ShopResult Cancelled() => new ShopResult(ShopOutcome.Cancelled, null);
}
}