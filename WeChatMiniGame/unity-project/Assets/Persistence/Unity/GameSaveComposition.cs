using System;
using InkStone.GameSystems.Currency.Contracts;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Stamina.Contracts;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Participants;
using InkStone.Persistence.Runtime;

namespace InkStone.Persistence.Unity
{

/// <summary>供 Bootstrap 使用的显式存档组合入口，不包含服务定位。</summary>
public static class GameSaveComposition
{
    public static IGameSaveService CreateDefault(
        ICurrencySystem currency,
        IStaminaSystem stamina,
        IWarehouseSystem warehouse,
        IOrderSystem orders,
        string saveDirectory,
        string slot = "autosave",
        IInkstoneSettlementCalculator settlementCalculator = null)
    {
        if (currency == null) throw new ArgumentNullException(nameof(currency));
        if (stamina == null) throw new ArgumentNullException(nameof(stamina));
        if (warehouse == null) throw new ArgumentNullException(nameof(warehouse));
        if (orders == null) throw new ArgumentNullException(nameof(orders));

        var participants = new ISaveParticipant[]
        {
            new CurrencySaveParticipant(currency),
            new StaminaSaveParticipant(stamina),
            new WarehouseSaveParticipant(warehouse, settlementCalculator),
            new OrderSaveParticipant(orders)
        };

        ISaveStore store;
#if UNITY_WEBGL && !UNITY_EDITOR && INKSTONE_WECHAT
        store = new TwoGenerationSaveStore(new WeChatLocalSaveStorage());
#else
        store = new AtomicFileSaveStore(saveDirectory);
#endif
        return new SaveCoordinator(
            participants,
            store,
            new JsonSaveCodec(),
            slot);
    }
}
}
