using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace InkStone.SceneModules.Design.Contracts
{

public sealed class DesignRoute
{
    private readonly ReadOnlyCollection<DesignProcess> _subsequentProcesses;

    public DesignRoute(
        string id,
        string displayName,
        string description,
        IEnumerable<DesignProcess> subsequentProcesses)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A design route id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A design route display name cannot be empty.", nameof(displayName));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("A design route description cannot be empty.", nameof(description));
        }

        if (subsequentProcesses == null)
        {
            throw new ArgumentNullException(nameof(subsequentProcesses));
        }

        Id = id.Trim();
        DisplayName = displayName.Trim();
        Description = description.Trim();
        _subsequentProcesses = new List<DesignProcess>(subsequentProcesses).AsReadOnly();

        if (_subsequentProcesses.Count == 0)
        {
            throw new ArgumentException("A design route requires at least one subsequent process.", nameof(subsequentProcesses));
        }
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string Description { get; }

    public IReadOnlyList<DesignProcess> SubsequentProcesses => _subsequentProcesses;
}
}