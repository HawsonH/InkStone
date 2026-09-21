using System;

namespace InkStone.GameSystems.GameFlow.Runtime
{

public interface IFlowEntityIdGenerator
{
    string NewStoneId();
    string NewProductionId();
    string NewFinishedInkstoneId();
}

public sealed class GuidFlowEntityIdGenerator : IFlowEntityIdGenerator
{
    public string NewStoneId() => Create("stone");
    public string NewProductionId() => Create("production");
    public string NewFinishedInkstoneId() => Create("inkstone");

    private static string Create(string prefix) => $"{prefix}.{Guid.NewGuid():N}";
}
}
