using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Home.Contracts
{

public sealed class HomeResult : SceneResult
{
    private HomeResult(HomeAction action)
    {
        Action = action;
    }

    public HomeAction Action { get; }

    public static HomeResult OpenMap() => new(HomeAction.OpenMap);

    public static HomeResult OpenWarehouse() => new(HomeAction.OpenWarehouse);

    public static HomeResult OpenOrder() => new(HomeAction.OpenOrder);

    public static HomeResult QuitRequested() => new(HomeAction.QuitRequested);
}
}
