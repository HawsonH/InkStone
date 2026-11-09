namespace InkStone.Global.Contracts.Composition
{

/// <summary>
/// Bootstrap-only registration hook. Implementations must register, never start gameplay.
/// </summary>
public interface IGameInstaller
{
    void Install(IGameCompositionBuilder builder);
}
}