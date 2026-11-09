using System;

namespace InkStone.Global.Contracts.Navigation
{

public enum SceneNavigationPhase
{
    Registration,
    Loading,
    RootDiscovery,
    Initialization,
    Starting,
    Completion,
    Cleanup,
}

/// <summary>
/// Indicates a registration, loading, root-discovery, or module-lifecycle failure.
/// Expected gameplay outcomes must be expressed by a module result instead.
/// </summary>
public sealed class SceneNavigationException : Exception
{
    public SceneNavigationException(SceneId sceneId, SceneNavigationPhase phase, Exception innerException)
        : base($"Scene navigation for '{sceneId}' failed during {phase}.", innerException)
    {
        SceneId = sceneId;
        Phase = phase;
    }

    public SceneId SceneId { get; }

    public SceneNavigationPhase Phase { get; }
}
}