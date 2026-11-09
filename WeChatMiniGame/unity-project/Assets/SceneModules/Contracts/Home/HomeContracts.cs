using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Home.Contracts
{
public static class HomeSceneId
{
    public static readonly SceneId Value = new SceneId("module.home");
}

public sealed class HomeRequest : SceneRequest
{
    public HomeRequest(
        int currentStamina,
        int maximumStamina,
        int coins,
        int pendingOrderCount,
        IStaminaPurchaseSubmission staminaPurchase = null)
    {
        if (maximumStamina <= 0)
        {
            throw new System.ArgumentOutOfRangeException(nameof(maximumStamina));
        }

        if (currentStamina < 0 || currentStamina > maximumStamina)
        {
            throw new System.ArgumentOutOfRangeException(nameof(currentStamina));
        }

        if (coins < 0)
        {
            throw new System.ArgumentOutOfRangeException(nameof(coins));
        }

        if (pendingOrderCount < 0)
        {
            throw new System.ArgumentOutOfRangeException(nameof(pendingOrderCount));
        }

        CurrentStamina = currentStamina;
        MaximumStamina = maximumStamina;
        Coins = coins;
        PendingOrderCount = pendingOrderCount;
        StaminaPurchase = staminaPurchase ?? UnavailableStaminaPurchaseSubmission.Instance;
    }

    public int CurrentStamina { get; }
    public int MaximumStamina { get; }
    public int Coins { get; }
    public int PendingOrderCount { get; }
    public IStaminaPurchaseSubmission StaminaPurchase { get; }
}

public enum HomeAction
{
    OpenMap,
    OpenWarehouse,
    OpenOrders,
    OpenWorkshop,
    OpenShop,
    QuitRequested
}

public sealed class HomeResult : SceneResult
{
    private HomeResult(HomeAction action) => Action = action;

    public HomeAction Action { get; }

    public static HomeResult OpenMap() => new HomeResult(HomeAction.OpenMap);
    public static HomeResult OpenWarehouse() => new HomeResult(HomeAction.OpenWarehouse);
    public static HomeResult OpenOrders() => new HomeResult(HomeAction.OpenOrders);
    public static HomeResult OpenWorkshop() => new HomeResult(HomeAction.OpenWorkshop);
    public static HomeResult OpenShop() => new HomeResult(HomeAction.OpenShop);
    public static HomeResult QuitRequested() => new HomeResult(HomeAction.QuitRequested);
}
}
