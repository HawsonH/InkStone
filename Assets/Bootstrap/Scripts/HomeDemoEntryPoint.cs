using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

internal sealed class HomeDemoEntryPoint : IGameEntryPoint
{
    private readonly ISceneNavigator _navigator;

    public HomeDemoEntryPoint(ISceneNavigator navigator)
    {
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var result = await _navigator.NavigateAsync<HomeRequest, HomeResult>(
                HomeSceneId.Value,
                new HomeRequest("端砚作坊", "从一块原石开始，完成属于你的端砚。"),
                cancellationToken);

            if (result.Action == HomeAction.OpenMap)
            {
                var mapResult = await _navigator.NavigateAsync<MapRequest, MapResult>(
                    MapSceneId.Value,
                    new MapRequest(new[]
                    {
                        new MapLocationSnapshot("qixing", "七星岩", "山水环抱、岩层纹理清晰的采石区域。", MapMaterial.DuanStone, "端石"),
                        new MapLocationSnapshot("beiling", "北岭", "山岭之间分布着自然层理丰富的石材。", MapMaterial.DuanStone, "端石"),
                        new MapLocationSnapshot("duanxi", "端溪", "端砚石的重要产地，蕴藏优质端石。", MapMaterial.DuanStone, "端石")
                    }),
                    cancellationToken);
                Debug.Log(DescribeMap(mapResult));
                continue;
            }

            if (result.Action == HomeAction.OpenWarehouse)
            {
                var warehouseResult = await _navigator.NavigateAsync<WarehouseRequest, WarehouseResult>(
                    WarehouseSceneId.Value,
                    new WarehouseRequest(new[]
                    {
                        new WarehouseItemSnapshot("raw-stone-001", "端砚原石", WarehouseItemState.RawStone, null),
                        new WarehouseItemSnapshot("working-001", "云纹端砚半成品", WarehouseItemState.WorkInProgressInkstone, null),
                        new WarehouseItemSnapshot("finished-001", "经典端砚成品", WarehouseItemState.FinishedInkstone, 93)
                    }),
                    cancellationToken);
                Debug.Log(warehouseResult.Outcome == WarehouseOutcome.Selected ? "Warehouse item selected." : "Warehouse returned.");
                continue;
            }

            if (result.Action == HomeAction.OpenOrder)
            {
                await _navigator.NavigateAsync<OrderRequest, OrderResult>(
                    OrderSceneId.Value,
                    new OrderRequest(
                        new[] { new OrderOfferSnapshot("order-001", "云纹端砚委托", "完成一方端砚。", new OrderRequirement("classic", "经典端砚", 80), 500, "铜钱") },
                        new[] { new OrderFinishedInkstoneSnapshot("work-001", "经典端砚", "classic", "经典端砚", 93) }),
                    cancellationToken);
                continue;
            }

            Debug.Log(Describe(result.Action));
            return;
        }
    }

    private static string Describe(HomeAction action)
    {
        return action switch
        {
            HomeAction.OpenMap =>
                "Home selected action 'OpenMap'. A future GameSystem will map this action to a destination scene.",
            HomeAction.OpenWarehouse =>
                "Home selected action 'OpenWarehouse'. A future GameSystem will map this action to a destination scene.",
            HomeAction.QuitRequested =>
                "Home selected action 'QuitRequested'. A future GameSystem will decide whether to exit the application.",
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown home action.")
        };
    }

    private static string DescribeMap(MapResult result)
    {
        return result.Outcome == MapOutcome.Selected && result.SelectedLocation != null
            ? $"Map selected '{result.SelectedLocation.DisplayName}'."
            : "Map navigation was cancelled.";
    }
}
}
