using System;

namespace InkStone.GameSystems.Currency.Contracts
{

/// <summary>
/// 铜钱的唯一业务修改入口。
/// 具体采石、订单或销售系统只说明增减原因，不直接改写余额。
/// </summary>
public interface ICurrencySystem
{
    /// <summary>当前铜钱数量。</summary>
    int Coins { get; }

    /// <summary>余额发生真实变化后触发，并携带变化后的完整快照。</summary>
    event Action<CurrencySnapshot> Changed;

    /// <summary>增加铜钱。数量必须大于零。</summary>
    void Add(int amount);

    /// <summary>
    /// 尝试扣除铜钱。余额不足时返回 false，并保持原余额不变。
    /// </summary>
    bool TrySpend(int amount);

    /// <summary>取得可供显示或持久化使用的当前快照。</summary>
    CurrencySnapshot CaptureSnapshot();

    /// <summary>以已经读取的业务快照替换当前状态。</summary>
    void Restore(CurrencySnapshot snapshot);
}
}