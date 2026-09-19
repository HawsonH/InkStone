using System;
using InkStone.SceneModules.Map.Contracts;

namespace InkStone.SceneModules.Map
{

public static class MapSelectionRules
{
    public static void EnsureValid(MapLocationSnapshot location)
    {
        if (location == null)
        {
            throw new ArgumentNullException(nameof(location));
        }

        if (string.IsNullOrWhiteSpace(location.Id) ||
            string.IsNullOrWhiteSpace(location.DisplayName) ||
            string.IsNullOrWhiteSpace(location.Description) ||
            string.IsNullOrWhiteSpace(location.MaterialDisplayName))
        {
            throw new ArgumentException("A map location contains an invalid text value.", nameof(location));
        }

        if (!Enum.IsDefined(typeof(MapMaterial), location.Material))
        {
            throw new ArgumentOutOfRangeException(nameof(location), location.Material, "The map material is not defined.");
        }
    }

    public static void EnsureSelectable(MapRequest request, MapLocationSnapshot location)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        EnsureValid(location);
        foreach (var candidate in request.Locations)
        {
            if (ReferenceEquals(candidate, location))
            {
                return;
            }
        }

        throw new ArgumentException("The selected location does not belong to this map request.", nameof(location));
    }
}
}