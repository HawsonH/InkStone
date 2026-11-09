using System;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Bootstrap-owned mapping from a stable logical identifier to a loader-specific location.
/// </summary>
public sealed class SceneRegistration
{
    public SceneRegistration(SceneId sceneId, string sceneLocation)
    {
        if (string.IsNullOrWhiteSpace(sceneId.Value))
        {
            throw new ArgumentException("A registration requires a valid scene identifier.", nameof(sceneId));
        }

        if (string.IsNullOrWhiteSpace(sceneLocation))
        {
            throw new ArgumentException("A scene location cannot be null, empty, or whitespace.", nameof(sceneLocation));
        }

        SceneId = sceneId;
        SceneLocation = sceneLocation.Trim();
    }

    public SceneId SceneId { get; }

    public string SceneLocation { get; }
}
}