using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class OrderDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string OrderScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(OrderSceneId.Value, OrderScenePath));
        builder.SetEntryPoint(new OrderDemoEntryPoint(builder.Navigator));
    }
}
}