using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// Bootstrap-populated registry. A logical scene identifier can be registered exactly once.
/// </summary>
public sealed class SceneRegistrationRegistry
{
    private readonly Dictionary<SceneId, SceneRegistration> _registrations = new();

    public void Register(SceneRegistration registration)
    {
        if (registration == null)
        {
            throw new ArgumentNullException(nameof(registration));
        }

        if (!_registrations.TryAdd(registration.SceneId, registration))
        {
            throw new InvalidOperationException($"Scene '{registration.SceneId}' is already registered.");
        }
    }

    public bool TryGet(SceneId sceneId, out SceneRegistration registration) =>
        _registrations.TryGetValue(sceneId, out registration!);
}
}