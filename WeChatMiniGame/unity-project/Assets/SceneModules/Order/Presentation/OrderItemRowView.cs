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
        InkStone.Shared.LocalizedText.Set(_nameText!, order.DisplayName);
        InkStone.Shared.LocalizedText.Set(_descriptionText!, order.Description);
        InkStone.Shared.LocalizedText.Set(_requirementText!, $"品级：{order.Requirement.GradeDisplayName ?? "不限"} | 最低评分：{order.Requirement.MinimumTotalScore?.ToString() ?? "不限"}");
        InkStone.Shared.LocalizedText.Set(_rewardText!, $"报酬：{order.RewardCoins} 铜钱");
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
