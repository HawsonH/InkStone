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

    public void Bind(ShopFinishedInkstoneSnapshot inkstone, Action onSelected)
    {
        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        RequireViewReferences();
        Dispose();
        _nameText!.text = inkstone.DisplayName;
        _routeText!.text = $"Route: {inkstone.RouteDisplayName}";
        _totalScoreText!.text = $"Total Score: {inkstone.TotalScore}";
        _salePriceText!.text = $"Sale Price: {inkstone.SalePrice} {inkstone.CurrencyDisplayName}";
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