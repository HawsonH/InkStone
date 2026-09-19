using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Carving.Contracts
{

public sealed class CarvingRequest : SceneRequest
{
    public CarvingRequest(CarvingProcessSnapshot process)
    {
        Process = process ?? throw new ArgumentNullException(nameof(process));
    }

    public CarvingProcessSnapshot Process { get; }
}
}