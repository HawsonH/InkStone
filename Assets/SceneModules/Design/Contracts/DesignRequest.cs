using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Design.Contracts
{

public sealed class DesignRequest : SceneRequest
{
    public DesignRequest(DesignStoneSnapshot stone)
    {
        Stone = stone ?? throw new ArgumentNullException(nameof(stone));
    }

    public DesignStoneSnapshot Stone { get; }
}
}