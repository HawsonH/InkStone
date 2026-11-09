using System;
using System.Threading;
using InkStone.Global.Contracts.Feedback;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Explicit, stable capabilities supplied to one module navigation lifetime.
/// Do not add a general-purpose service lookup API to this type.
/// </summary>
public sealed class SceneModuleContext
{
    public SceneModuleContext(
        SceneId sceneId,
        CancellationToken cancellationToken,
        ISceneModuleLogger logger,
        ISceneFeedback feedback = null)
    {
        if (string.IsNullOrWhiteSpace(sceneId.Value))
        {
            throw new ArgumentException("A context requires a valid scene identifier.", nameof(sceneId));
        }

        SceneId = sceneId;
        CancellationToken = cancellationToken;
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        Feedback = feedback ?? NullSceneFeedback.Instance;
    }

    public SceneId SceneId { get; }

    public CancellationToken CancellationToken { get; }

    public ISceneModuleLogger Logger { get; }
    public ISceneFeedback Feedback { get; }
}
}
