using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Map.Contracts
{

public enum MapOutcome
{
    Selected,
    Cancelled
}

public sealed class MapResult : SceneResult
{
    private MapResult(MapOutcome outcome, MapLocationSnapshot? selectedLocation)
    {
        Outcome = outcome;
        SelectedLocation = selectedLocation;
    }

    public MapOutcome Outcome { get; }

    public MapLocationSnapshot? SelectedLocation { get; }

    public static MapResult Selected(MapLocationSnapshot selectedLocation) =>
        new(MapOutcome.Selected, selectedLocation ?? throw new ArgumentNullException(nameof(selectedLocation)));

    public static MapResult Cancelled() => new(MapOutcome.Cancelled, null);
}
}