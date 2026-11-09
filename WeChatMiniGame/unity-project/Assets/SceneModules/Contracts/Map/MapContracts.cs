using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Map.Contracts
{
public static class MapSceneId
{
    public static readonly SceneId Value = new SceneId("module.map");
}

public sealed class MapLocationSnapshot
{
    public MapLocationSnapshot(
        string locationId,
        string displayName,
        string description,
        string materialId,
        string materialDisplayName,
        int staminaCost,
        bool isUnlocked,
        string lockReason = null)
    {
        LocationId = ContractGuards.RequireText(locationId, nameof(locationId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        Description = ContractGuards.RequireText(description, nameof(description));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        if (staminaCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(staminaCost));
        }

        if (isUnlocked && !string.IsNullOrWhiteSpace(lockReason))
        {
            throw new ArgumentException("已解锁地点不能带有锁定原因。", nameof(lockReason));
        }

        StaminaCost = staminaCost;
        IsUnlocked = isUnlocked;
        LockReason = ContractGuards.OptionalText(lockReason);
    }

    public string LocationId { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public int StaminaCost { get; }
    public bool IsUnlocked { get; }
    public string LockReason { get; }
}

public sealed class MapRequest : SceneRequest
{
    private readonly IReadOnlyList<MapLocationSnapshot> _locations;

    public MapRequest(IEnumerable<MapLocationSnapshot> locations, int currentStamina)
    {
        _locations = ContractGuards.CopyNotNull(locations, nameof(locations));
        ContractGuards.EnsureNonNegative(currentStamina, nameof(currentStamina));
        CurrentStamina = currentStamina;
    }

    public IReadOnlyList<MapLocationSnapshot> Locations => _locations;
    public int CurrentStamina { get; }
}

public enum MapOutcome
{
    TravelRequested,
    Cancelled
}

public sealed class MapResult : SceneResult
{
    private MapResult(MapOutcome outcome, string locationId)
    {
        Outcome = outcome;
        LocationId = locationId;
    }

    public MapOutcome Outcome { get; }
    public string LocationId { get; }

    public static MapResult TravelRequested(string locationId) =>
        new MapResult(
            MapOutcome.TravelRequested,
            ContractGuards.RequireText(locationId, nameof(locationId)));

    public static MapResult Cancelled() => new MapResult(MapOutcome.Cancelled, null);
}
}