using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Quarry.Contracts
{
public static class QuarrySceneId
{
    public static readonly SceneId Value = new SceneId("module.quarry");
}

public sealed class QuarryRequest : SceneRequest
{
    public QuarryRequest(
        string locationId,
        string locationDisplayName,
        string materialId,
        string materialDisplayName,
        int currentStamina,
        int staminaCost)
        : this(
            locationId,
            locationDisplayName,
            materialId,
            materialDisplayName,
            currentStamina,
            currentStamina,
            staminaCost,
            0,
            UnavailableQuarryRoundSubmission.Instance,
            UnavailableStaminaPurchaseSubmission.Instance)
    {
    }
    public QuarryRequest(
        string locationId,
        string locationDisplayName,
        string materialId,
        string materialDisplayName,
        int currentStamina,
        int maximumStamina,
        int staminaCost,
        IQuarryRoundSubmission roundSubmission)
        : this(
            locationId,
            locationDisplayName,
            materialId,
            materialDisplayName,
            currentStamina,
            maximumStamina,
            staminaCost,
            0,
            roundSubmission,
            UnavailableStaminaPurchaseSubmission.Instance)
    {
    }

    public QuarryRequest(
        string locationId,
        string locationDisplayName,
        string materialId,
        string materialDisplayName,
        int currentStamina,
        int maximumStamina,
        int staminaCost,
        int coins,
        IQuarryRoundSubmission roundSubmission,
        IStaminaPurchaseSubmission staminaPurchase)
    {
        LocationId = ContractGuards.RequireText(locationId, nameof(locationId));
        LocationDisplayName = ContractGuards.RequireText(locationDisplayName, nameof(locationDisplayName));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        ContractGuards.EnsureNonNegative(currentStamina, nameof(currentStamina));
        ContractGuards.EnsureNonNegative(maximumStamina, nameof(maximumStamina));
        if (currentStamina > maximumStamina)
        {
            throw new ArgumentOutOfRangeException(nameof(currentStamina));
        }
        if (staminaCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(staminaCost));
        }
        ContractGuards.EnsureNonNegative(coins, nameof(coins));

        CurrentStamina = currentStamina;
        MaximumStamina = maximumStamina;
        StaminaCost = staminaCost;
        Coins = coins;
        RoundSubmission = roundSubmission ?? throw new ArgumentNullException(nameof(roundSubmission));
        StaminaPurchase = staminaPurchase ?? throw new ArgumentNullException(nameof(staminaPurchase));
    }

    public string LocationId { get; }
    public string LocationDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public int CurrentStamina { get; }
    public int MaximumStamina { get; }
    public int StaminaCost { get; }
    public int Coins { get; }
    public IQuarryRoundSubmission RoundSubmission { get; }
    public IStaminaPurchaseSubmission StaminaPurchase { get; }
    public bool CanStart => CurrentStamina >= StaminaCost;
}

public sealed class UnavailableQuarryRoundSubmission : IQuarryRoundSubmission
{
    public static readonly UnavailableQuarryRoundSubmission Instance = new UnavailableQuarryRoundSubmission();

    public Task<QuarryRoundReceipt> SubmitAsync(string roundId, CancellationToken cancellationToken) =>
        Task.FromResult(new QuarryRoundReceipt(roundId, Array.Empty<QuarriedStoneRewardSnapshot>(), 0, 0, false,
            "采石服务尚未配置。"));

    public Task<QuarryRoundReceipt> RetrySaveAsync(string roundId, CancellationToken cancellationToken) =>
        SubmitAsync(roundId, cancellationToken);
}

/// <summary>
/// The Quarry scene receives this narrow capability instead of direct access to stamina,
/// inventory, save, or random-generation services.
/// </summary>
public interface IQuarryRoundSubmission
{
    Task<QuarryRoundReceipt> SubmitAsync(string roundId, CancellationToken cancellationToken);

    Task<QuarryRoundReceipt> RetrySaveAsync(string roundId, CancellationToken cancellationToken);
}

public sealed class QuarriedStoneRewardSnapshot
{
    public QuarriedStoneRewardSnapshot(string stoneId, QuarriedStoneSnapshot stone)
    {
        StoneId = ContractGuards.RequireText(stoneId, nameof(stoneId));
        Stone = stone ?? throw new ArgumentNullException(nameof(stone));
    }

    public string StoneId { get; }
    public QuarriedStoneSnapshot Stone { get; }
}

public sealed class QuarryRoundReceipt
{
    public QuarryRoundReceipt(
        string roundId,
        IReadOnlyList<QuarriedStoneRewardSnapshot> rewards,
        int currentStamina,
        int maximumStamina,
        bool saved,
        string failureMessage = null)
    {
        RoundId = ContractGuards.RequireText(roundId, nameof(roundId));
        Rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
        ContractGuards.EnsureNonNegative(currentStamina, nameof(currentStamina));
        ContractGuards.EnsureNonNegative(maximumStamina, nameof(maximumStamina));
        if (currentStamina > maximumStamina) throw new ArgumentOutOfRangeException(nameof(currentStamina));
        CurrentStamina = currentStamina;
        MaximumStamina = maximumStamina;
        Saved = saved;
        FailureMessage = failureMessage;
    }

    public string RoundId { get; }
    public IReadOnlyList<QuarriedStoneRewardSnapshot> Rewards { get; }
    public int CurrentStamina { get; }
    public int MaximumStamina { get; }
    public bool Saved { get; }
    public string FailureMessage { get; }
}

public sealed class QuarriedStoneSnapshot
{
    public QuarriedStoneSnapshot(
        string rawStoneContentId,
        string shapeId,
        string shapeDisplayName,
        string materialId,
        string materialDisplayName,
        string gradeId,
        string gradeDisplayName,
        int baseScore)
    {
        RawStoneContentId = ContractGuards.RequireText(rawStoneContentId, nameof(rawStoneContentId));
        ShapeId = ContractGuards.RequireText(shapeId, nameof(shapeId));
        ShapeDisplayName = ContractGuards.RequireText(shapeDisplayName, nameof(shapeDisplayName));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        GradeId = ContractGuards.RequireText(gradeId, nameof(gradeId));
        GradeDisplayName = ContractGuards.RequireText(gradeDisplayName, nameof(gradeDisplayName));
        ContractGuards.EnsureNonNegative(baseScore, nameof(baseScore));
        BaseScore = baseScore;
    }

    /// <summary>原石美术内容身份，不是玩家物品实例 ID。</summary>
    public string RawStoneContentId { get; }
    public string ShapeId { get; }
    public string ShapeDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public string GradeId { get; }
    public string GradeDisplayName { get; }
    public int BaseScore { get; }
}

public enum QuarryOutcome
{
    Succeeded,
    Cancelled
}

public enum QuarryCompletionAction
{
    OpenDesign,
    OpenWarehouse
}

public sealed class QuarryResult : SceneResult
{
    private QuarryResult(
        QuarryOutcome outcome,
        QuarryCompletionAction? completionAction,
        string focusStoneId = null)
    {
        Outcome = outcome;
        CompletionAction = completionAction;
        FocusStoneId = string.IsNullOrWhiteSpace(focusStoneId) ? null : focusStoneId.Trim();
    }

    public QuarryOutcome Outcome { get; }
    public QuarryCompletionAction? CompletionAction { get; }
    public string FocusStoneId { get; }

    public static QuarryResult Succeeded(QuarryCompletionAction completionAction)
    {
        ContractGuards.EnsureDefined(completionAction, nameof(completionAction));
        return new QuarryResult(
            QuarryOutcome.Succeeded,
            completionAction);
    }

    public static QuarryResult Succeeded(QuarryCompletionAction completionAction, string focusStoneId)
    {
        ContractGuards.EnsureDefined(completionAction, nameof(completionAction));
        return new QuarryResult(
            QuarryOutcome.Succeeded,
            completionAction,
            ContractGuards.RequireText(focusStoneId, nameof(focusStoneId)));
    }

    [Obsolete("采石奖励已在每轮完成时提交；此重载仅用于旧测试和兼容调用。")]
    public static QuarryResult Succeeded(
        QuarriedStoneSnapshot ignoredStone,
        QuarryCompletionAction completionAction) => Succeeded(completionAction);

    public static QuarryResult Cancelled() => new QuarryResult(QuarryOutcome.Cancelled, null);
}
}
