using System;

namespace InkStone.GameSystems.Stamina.Contracts
{

/// <summary>
/// 体力的唯一业务修改入口。采石等玩法只发起消耗请求，不直接改写数值。
/// </summary>
public interface IStaminaSystem
{
    int Current { get; }

    int Maximum { get; }

    /// <summary>体力状态发生真实变化后触发。</summary>
    event Action<StaminaSnapshot> Changed;

    /// <summary>尝试消耗体力；体力不足时保持状态不变并返回 false。</summary>
    bool TryConsume(int amount);

    /// <summary>恢复体力，但不会超过当前上限。</summary>
    void Recover(int amount);

    /// <summary>修改体力上限；降低上限时会同步截断当前体力。</summary>
    void SetMaximum(int maximum);

    StaminaSnapshot CaptureSnapshot();

    void Restore(StaminaSnapshot snapshot);
}
}