using System;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{

public sealed class OrderItemRowView : MonoBehaviour, IDisposable
{
    [SerializeField] private Text? _nameText;
    [SerializeField] private Text? _descriptionText;
    [SerializeField] private Text? _requirementText;
    [SerializeField] private Text? _rewardText;
    [SerializeField] private Button? _selectButton;

    private Action? _onSelected;

    public Button SelectButton => _selectButton ??
        throw new InvalidOperationException("Order item row requires a Select Order button.");

    public void Bind(OrderOfferSnapshot order, Action onSelected)
    {
        if (order == null)
        {
            throw new ArgumentNullException(nameof(order));
        }

        RequireViewReferences();
        Dispose();
        _nameText!.text = order.DisplayName;
        _descriptionText!.text = order.Description;
        _requirementText!.text = FormatRequirement(order.Requirement);
        _rewardText!.text = $"Reward: {order.RewardCoins} coins";
        _onSelected = onSelected ?? throw new ArgumentNullException(nameof(onSelected));
        _selectButton!.interactable = true;
        _selectButton.onClick.AddListener(NotifySelected);
    }

    public void SetInteractable(bool interactable) => SelectButton.interactable = interactable;

    public void Dispose()
    {
        if (_selectButton != null)
        {
            _selectButton.onClick.RemoveListener(NotifySelected);
        }

        _onSelected = null;
    }

    private void NotifySelected() => _onSelected?.Invoke();

    private static string FormatRequirement(OrderRequirementSnapshot requirement)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (requirement.ShapeDisplayName != null) parts.Add($"Shape: {requirement.ShapeDisplayName}");
        if (requirement.MaterialDisplayName != null) parts.Add($"Material: {requirement.MaterialDisplayName}");
        if (requirement.GradeDisplayName != null) parts.Add($"Grade: {requirement.GradeDisplayName}");
        if (requirement.DesignDisplayName != null) parts.Add($"Design: {requirement.DesignDisplayName}");
        if (requirement.MinimumTotalScore.HasValue) parts.Add($"Min Score: {requirement.MinimumTotalScore.Value}");
        if (requirement.MaximumTotalScore.HasValue) parts.Add($"Max Score: {requirement.MaximumTotalScore.Value}");
        return parts.Count == 0 ? "No additional requirements" : string.Join(" | ", parts);
    }

    private void RequireViewReferences()
    {
        if (_nameText == null || _descriptionText == null || _requirementText == null ||
            _rewardText == null || _selectButton == null)
        {
            throw new InvalidOperationException("OrderItemRowView requires all UI references to be assigned.");
        }
    }
}
}