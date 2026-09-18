using System;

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