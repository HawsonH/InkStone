using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class WarehouseDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string WarehouseScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(WarehouseSceneId.Value, WarehouseScenePath));
        builder.SetEntryPoint(new WarehouseDemoEntryPoint(builder.Navigator));
    }

    private sealed class WarehouseDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public WarehouseDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var items = new List<WarehouseItemSnapshot>
            {
                new("raw-stone-001", "端砚原石", WarehouseItemState.RawStone, null),
                new("in-progress-inkstone-001", "云纹端砚半成品", WarehouseItemState.WorkInProgressInkstone, null),
                new("finished-inkstone-001", "经典端砚成品", WarehouseItemState.FinishedInkstone, 210)
            };
            var result = await _navigator.NavigateAsync<WarehouseRequest, WarehouseResult>(
                WarehouseSceneId.Value,
                new WarehouseRequest(items),
                cancellationToken);

            Debug.Log(Describe(result));
        }

        private static string Describe(WarehouseResult result)
        {
            if (result.Outcome == WarehouseOutcome.Cancelled || result.SelectedItem == null)
            {
                return "Warehouse completed with outcome 'Cancelled'. No item was selected.";
            }

            var item = result.SelectedItem;
            var score = item.Score.HasValue ? $" Score: {item.Score.Value}." : string.Empty;
            return $"Warehouse selected item '{item.DisplayName}'. State: {item.State}.{score}";
        }
    }
}
}