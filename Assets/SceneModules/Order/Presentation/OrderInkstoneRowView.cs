using System;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{

public sealed class OrderInkstoneRowView : MonoBehaviour, IDisposable
{
    [SerializeField] private Text? _nameText;
    [SerializeField] private Text? _routeText;
    [SerializeField] private Text? _scoreText;
    [SerializeField] private Button? _selectButton;

    private Action? _onSelected;

    public Button SelectButton => _selectButton ??
        throw new InvalidOperationException("Order inkstone row requires a Select Inkstone button.");

    public void Bind(FinishedInkstoneSnapshot inkstone, Action onSelected)
    {
        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        RequireViewReferences();
        Dispose();
        _nameText!.text = inkstone.DisplayName;
        _routeText!.text = $"Design: {inkstone.DesignDisplayName}";
        _scoreText!.text = $"Total Score: {inkstone.TotalScore}";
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
        if (_nameText == null || _routeText == null || _scoreText == null || _selectButton == null)
        {
            throw new InvalidOperationException("OrderInkstoneRowView requires all UI references to be assigned.");
        }
    }
}
}