using System;

namespace InkStone.SceneModules.Warehouse.Contracts
{

public sealed class WarehouseItemSnapshot
{
    public WarehouseItemSnapshot(string id, string displayName, WarehouseItemState state, int? score)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("An item id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("An item display name cannot be empty.", nameof(displayName));
        }

        if (!Enum.IsDefined(typeof(WarehouseItemState), state))
        {
            throw new ArgumentOutOfRangeException(nameof(state), state, "The warehouse item state is not defined.");
        }

        if (state == WarehouseItemState.FinishedInkstone)
        {
            if (!score.HasValue)
            {
                throw new ArgumentException("A finished inkstone must have a score.", nameof(score));
            }

            if (score.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(score), score, "An item score cannot be negative.");
            }
        }
        else if (score.HasValue)
        {
            throw new ArgumentException("Only a finished inkstone can have a score.", nameof(score));
        }

        Id = id.Trim();
        DisplayName = displayName.Trim();
        State = state;
        Score = score;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public WarehouseItemState State { get; }

    public int? Score { get; }
}
}