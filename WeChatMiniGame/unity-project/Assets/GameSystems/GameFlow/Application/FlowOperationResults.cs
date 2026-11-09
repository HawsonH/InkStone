using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>业务提交未成功时可供流程层稳定处理的原因。</summary>
public enum FlowOperationFailure
{
    None = 0,
    NotFound = 1,
    InsufficientStamina = 2,
    InvalidState = 3,
    Conflict = 4,
    RequirementNotMet = 5
}

/// <summary>不产生新实体 ID 的业务提交结果。</summary>
public class FlowOperationResult
{
    protected FlowOperationResult(bool succeeded, FlowOperationFailure failure, string message)
    {
        if (succeeded && failure != FlowOperationFailure.None)
        {
            throw new ArgumentException("成功结果不能包含失败原因。", nameof(failure));
        }

        if (!succeeded && failure == FlowOperationFailure.None)
        {
            throw new ArgumentException("失败结果必须包含失败原因。", nameof(failure));
        }

        Succeeded = succeeded;
        Failure = failure;
        Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
    }

    public bool Succeeded { get; }

    public FlowOperationFailure Failure { get; }

    /// <summary>供日志或未来提示层使用，不参与路由判断。</summary>
    public string Message { get; }

    public static FlowOperationResult Success() =>
        new FlowOperationResult(true, FlowOperationFailure.None, null);

    public static FlowOperationResult Failed(FlowOperationFailure failure, string message = null) =>
        new FlowOperationResult(false, RequireFailure(failure), message);

    protected static FlowOperationFailure RequireFailure(FlowOperationFailure failure)
    {
        if (failure == FlowOperationFailure.None || !Enum.IsDefined(typeof(FlowOperationFailure), failure))
        {
            throw new ArgumentOutOfRangeException(nameof(failure));
        }

        return failure;
    }
}

/// <summary>兼容数据迁移结果；成功时报告实际转换的实体数量。</summary>
public sealed class FlowMigrationOperationResult : FlowOperationResult
{
    private FlowMigrationOperationResult(
        bool succeeded,
        int migratedCount,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        if (migratedCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(migratedCount));
        }

        MigratedCount = migratedCount;
    }

    public int MigratedCount { get; }

    public bool Changed => MigratedCount > 0;

    public static FlowMigrationOperationResult Success(int migratedCount) =>
        new FlowMigrationOperationResult(
            true,
            migratedCount,
            FlowOperationFailure.None,
            null);

    public new static FlowMigrationOperationResult Failed(
        FlowOperationFailure failure,
        string message = null) =>
        new FlowMigrationOperationResult(false, 0, RequireFailure(failure), message);
}

/// <summary>成功后产生或确认一个稳定实体 ID 的业务提交结果。</summary>
public sealed class FlowEntityOperationResult : FlowOperationResult
{
    private FlowEntityOperationResult(
        bool succeeded,
        string entityId,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        EntityId = entityId;
    }

    public string EntityId { get; }

    public static FlowEntityOperationResult Success(string entityId) =>
        new FlowEntityOperationResult(
            true,
            FlowIntentGuards.RequireId(entityId, nameof(entityId)),
            FlowOperationFailure.None,
            null);

    public new static FlowEntityOperationResult Failed(
        FlowOperationFailure failure,
        string message = null) =>
        new FlowEntityOperationResult(false, null, RequireFailure(failure), message);
}

/// <summary>一轮采石已原子扣体力并入库后的业务回执。</summary>
public sealed class FlowQuarryRoundOperationResult : FlowOperationResult
{
    private FlowQuarryRoundOperationResult(
        bool succeeded,
        IReadOnlyList<FlowQuarryReward> stones,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        Stones = stones ?? Array.Empty<FlowQuarryReward>();
    }

    public IReadOnlyList<FlowQuarryReward> Stones { get; }

    public static FlowQuarryRoundOperationResult Success(IReadOnlyList<FlowQuarryReward> stones) =>
        new FlowQuarryRoundOperationResult(true, stones, FlowOperationFailure.None, null);

    public new static FlowQuarryRoundOperationResult Failed(
        FlowOperationFailure failure,
        string message = null) =>
        new FlowQuarryRoundOperationResult(false, Array.Empty<FlowQuarryReward>(), RequireFailure(failure), message);
}

/// <summary>Authoritative result of a stamina purchase before its persistence acknowledgement.</summary>
public sealed class FlowStaminaPurchaseOperationResult : FlowOperationResult
{
    private FlowStaminaPurchaseOperationResult(
        bool succeeded,
        int currentStamina,
        int maximumStamina,
        int coins,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        CurrentStamina = currentStamina;
        MaximumStamina = maximumStamina;
        Coins = coins;
    }

    public int CurrentStamina { get; }
    public int MaximumStamina { get; }
    public int Coins { get; }

    public static FlowStaminaPurchaseOperationResult Success(int currentStamina, int maximumStamina, int coins) =>
        new FlowStaminaPurchaseOperationResult(true, currentStamina, maximumStamina, coins, FlowOperationFailure.None, null);

    public static FlowStaminaPurchaseOperationResult Failed(
        int currentStamina,
        int maximumStamina,
        int coins,
        FlowOperationFailure failure,
        string message) =>
        new FlowStaminaPurchaseOperationResult(false, currentStamina, maximumStamina, coins, RequireFailure(failure), message);
}

public sealed class FlowQuarryReward
{
    public FlowQuarryReward(string stoneId, string rawStoneContentId, string shapeId, string materialId, string gradeId, int baseScore)
    {
        StoneId = FlowIntentGuards.RequireId(stoneId, nameof(stoneId));
        RawStoneContentId = FlowIntentGuards.RequireId(rawStoneContentId, nameof(rawStoneContentId));
        ShapeId = FlowIntentGuards.RequireId(shapeId, nameof(shapeId));
        MaterialId = FlowIntentGuards.RequireId(materialId, nameof(materialId));
        GradeId = FlowIntentGuards.RequireId(gradeId, nameof(gradeId));
        BaseScore = FlowIntentGuards.RequireScore(baseScore, nameof(baseScore));
    }

    public string StoneId { get; }
    public string RawStoneContentId { get; }
    public string ShapeId { get; }
    public string MaterialId { get; }
    public string GradeId { get; }
    public int BaseScore { get; }
}

/// <summary>工序提交结果；最终工序成功时携带新成品 ID。</summary>
public sealed class FlowProductionOperationResult : FlowOperationResult
{
    private FlowProductionOperationResult(
        bool succeeded,
        string finishedInkstoneId,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        FinishedInkstoneId = finishedInkstoneId;
    }

    public string FinishedInkstoneId { get; }

    public bool ProducedFinishedInkstone => FinishedInkstoneId != null;

    public static FlowProductionOperationResult Advanced() =>
        new FlowProductionOperationResult(true, null, FlowOperationFailure.None, null);

    public static FlowProductionOperationResult Finished(string finishedInkstoneId) =>
        new FlowProductionOperationResult(
            true,
            FlowIntentGuards.RequireId(finishedInkstoneId, nameof(finishedInkstoneId)),
            FlowOperationFailure.None,
            null);

    public new static FlowProductionOperationResult Failed(
        FlowOperationFailure failure,
        string message = null) =>
        new FlowProductionOperationResult(false, null, RequireFailure(failure), message);
}

/// <summary>仓库选择经权威业务状态复核后的路由结果。</summary>
public sealed class FlowRouteOperationResult : FlowOperationResult
{
    private FlowRouteOperationResult(
        bool succeeded,
        FlowRoute route,
        FlowOperationFailure failure,
        string message)
        : base(succeeded, failure, message)
    {
        Route = route;
    }

    public FlowRoute Route { get; }

    public static FlowRouteOperationResult Success(FlowRoute route) =>
        new FlowRouteOperationResult(
            true,
            route ?? throw new ArgumentNullException(nameof(route)),
            FlowOperationFailure.None,
            null);

    public new static FlowRouteOperationResult Failed(
        FlowOperationFailure failure,
        string message = null) =>
        new FlowRouteOperationResult(false, null, RequireFailure(failure), message);
}
}
