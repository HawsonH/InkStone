using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.PolishingWaxing.Contracts
{

public sealed class PolishingWaxingRequest : SceneRequest
{
    public PolishingWaxingRequest(PolishingWaxingProcessSnapshot process)
    {
        Process = process ?? throw new ArgumentNullException(nameof(process));
    }

    public PolishingWaxingProcessSnapshot Process { get; }
}
}