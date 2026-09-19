using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class HomeDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string HomeScenePath = "Assets/SceneModules/Home/Scenes/Home.unity";
    private const string MapScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";
    private const string WarehouseScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";
    private const string OrderScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(HomeSceneId.Value, HomeScenePath));
        builder.RegisterScene(new SceneRegistration(MapSceneId.Value, MapScenePath));
        builder.RegisterScene(new SceneRegistration(WarehouseSceneId.Value, WarehouseScenePath));
        builder.RegisterScene(new SceneRegistration(OrderSceneId.Value, OrderScenePath));
        builder.SetEntryPoint(new HomeDemoEntryPoint(builder.Navigator));
    }
}
}
