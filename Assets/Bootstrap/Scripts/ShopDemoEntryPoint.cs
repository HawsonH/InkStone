using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

internal sealed class ShopDemoEntryPoint : IGameEntryPoint
{
    private readonly ISceneNavigator _navigator;

    public ShopDemoEntryPoint(ISceneNavigator navigator)
    {
        _navigator = navigator ?? throw new System.ArgumentNullException(nameof(navigator));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var inkstones = new List<ShopFinishedInkstoneSnapshot>
        {
            new(
                "finished-classic-001", "经典端砚成品", "classic-inkstone", "经典端砚", 210, 300,
                "金币"),
            new(
                "finished-landscape-001", "山水端砚成品", "landscape-inkstone", "山水端砚", 180, 220,
                "金币"),
            new(
                "finished-cloud-001", "云纹端砚成品", "cloud-inkstone", "云纹端砚", 150, 160,
                "金币")
        };

        var result = await _navigator.NavigateAsync<ShopRequest, ShopResult>(
            ShopSceneId.Value,
            new ShopRequest(inkstones),
            cancellationToken);

        Debug.Log(Describe(result));
    }

    private static string Describe(ShopResult result)
    {
        if (result.Outcome == ShopOutcome.Cancelled)
        {
            return "Shop completed with outcome 'Cancelled'. No sale was requested and no inventory or currency was changed.";
        }

        if (result.SelectedInkstone == null || !result.SalePrice.HasValue ||
            string.IsNullOrWhiteSpace(result.CurrencyDisplayName))
        {
            throw new System.InvalidOperationException("A Shop sale request must include an inkstone, sale price, and currency name.");
        }

        return $"Shop sale requested. Inkstone: '{result.SelectedInkstone.DisplayName}'. " +
               $"Sale price: {result.SalePrice.Value} {result.CurrencyDisplayName}. " +
               "A future ShopSystem, InventorySystem and CurrencySystem will remove the inkstone and apply the currency change.";
    }
}
}