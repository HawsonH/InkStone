using System;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{

public sealed class ShopFinishedInkstoneRowView : MonoBehaviour, IDisposable
{
    [SerializeField] private Text? _nameText;
    [SerializeField] private Text? _routeText;
    [SerializeField] private Text? _totalScoreText;
    [SerializeField] private Text? _salePriceText;
    [SerializeField] private Button? _selectButton;

    private Action? _onSelected;

    public Button SelectButton => _selectButton ??
        throw new InvalidOperationException("Shop finished inkstone row requires a Select button.");

    public void Bind(ShopItemSnapshot item, Action onSelected)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        RequireViewReferences();
        Dispose();
        var inkstone = item.Inkstone;
        InkStone.Shared.LocalizedText.Set(_nameText!, inkstone.DisplayName);
        InkStone.Shared.LocalizedText.Set(_routeText!, $"设计：{inkstone.DesignDisplayName}");
        InkStone.Shared.LocalizedText.Set(_totalScoreText!, $"品级：{inkstone.QualityDisplayName} · 总评分：{inkstone.TotalScore}");
        InkStone.Shared.LocalizedText.Set(_salePriceText!, $"售价：{item.SalePrice} 铜钱");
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
        if (_nameText == null || _routeText == null || _totalScoreText == null ||
            _salePriceText == null || _selectButton == null)
        {
            throw new InvalidOperationException("ShopFinishedInkstoneRowView requires all UI references to be assigned.");
        }
    }
}
}
