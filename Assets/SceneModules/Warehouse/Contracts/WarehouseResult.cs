using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Warehouse.Contracts
{

public enum WarehouseOutcome
{
    Selected,
    Cancelled
}

public sealed class WarehouseResult : SceneResult
{
    private WarehouseResult(WarehouseOutcome outcome, WarehouseItemSnapshot? selectedItem)
    {
        Outcome = outcome;
        SelectedItem = selectedItem;
    }

    public WarehouseOutcome Outcome { get; }

    public WarehouseItemSnapshot? SelectedItem { get; }

    public static WarehouseResult Selected(WarehouseItemSnapshot selectedItem) =>
        new(WarehouseOutcome.Selected, selectedItem ?? throw new ArgumentNullException(nameof(selectedItem)));

    public static WarehouseResult Cancelled() => new(WarehouseOutcome.Cancelled, null);
}
}