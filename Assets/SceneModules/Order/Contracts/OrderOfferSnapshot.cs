using System;

namespace InkStone.SceneModules.Order.Contracts
{

public sealed class OrderOfferSnapshot
{
    public OrderOfferSnapshot(
        string id,
        string displayName,
        string description,
        OrderRequirement requirement,
        int rewardCurrency,
        string rewardCurrencyDisplayName)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        Description = RequireText(description, nameof(description));
        Requirement = requirement ?? throw new ArgumentNullException(nameof(requirement));
        if (rewardCurrency <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rewardCurrency), rewardCurrency, "A reward must be positive.");
        }

        RewardCurrency = rewardCurrency;
        RewardCurrencyDisplayName = RequireText(rewardCurrencyDisplayName, nameof(rewardCurrencyDisplayName));
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public OrderRequirement Requirement { get; }
    public int RewardCurrency { get; }
    public string RewardCurrencyDisplayName { get; }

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