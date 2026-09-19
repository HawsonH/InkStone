using System;

namespace InkStone.SceneModules.Map.Contracts
{

public sealed class MapLocationSnapshot
{
    public MapLocationSnapshot(
        string id,
        string displayName,
        string description,
        MapMaterial material,
        string materialDisplayName)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        Description = RequireText(description, nameof(description));
        if (!Enum.IsDefined(typeof(MapMaterial), material))
        {
            throw new ArgumentOutOfRangeException(nameof(material), material, "The map material is not defined.");
        }

        Material = material;
        MaterialDisplayName = RequireText(materialDisplayName, nameof(materialDisplayName));
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string Description { get; }

    public MapMaterial Material { get; }

    public string MaterialDisplayName { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A map location text value cannot be null, empty, or whitespace.", parameterName);
        }

        return value.Trim();
    }
}
}