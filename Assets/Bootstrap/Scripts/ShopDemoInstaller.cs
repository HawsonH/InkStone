using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class ShopDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string ShopScenePath = "Assets/SceneModules/Shop/Scenes/Shop.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(ShopSceneId.Value, ShopScenePath));
        builder.SetEntryPoint(new ShopDemoEntryPoint(builder.Navigator));
    }
}
}