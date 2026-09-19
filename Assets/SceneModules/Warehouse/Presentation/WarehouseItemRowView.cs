using System;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{

public sealed class WarehouseItemRowView : MonoBehaviour, IDisposable
{
    [SerializeField] private Text? _nameText;
    [SerializeField] private Text? _stateText;
    [SerializeField] private Text? _scoreText;
    [SerializeField] private Button? _selectButton;

    private Action? _onSelected;

    public Button SelectButton => _selectButton ??
        throw new InvalidOperationException("Warehouse item row requires a Select button.");

    public void Bind(WarehouseItemSnapshot item, Action onSelected)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        RequireViewReferences();
        Dispose();
        _nameText!.text = item.DisplayName;
        _stateText!.text = item.Kind == WarehouseItemKind.InProgressInkstone
            ? $"State: {item.Kind} ({item.CurrentStep})"
            : $"State: {item.Kind}";
        _scoreText!.gameObject.SetActive(item.TotalScore.HasValue);
        _scoreText.text = item.TotalScore.HasValue ? $"Score: {item.TotalScore.Value}" : string.Empty;
        _onSelected = onSelected ?? throw new ArgumentNullException(nameof(onSelected));
        _selectButton!.interactable = true;
        _selectButton.onClick.AddListener(NotifySelected);
    }

    public void SetInteractable(bool interactable)
    {
        SelectButton.interactable = interactable;
    }

    public void Dispose()
    {
        if (_selectButton != null)
        {
            _selectButton.onClick.RemoveListener(NotifySelected);
        }

        _onSelected = null;
    }

    private void NotifySelected()
    {
        _onSelected?.Invoke();
    }

    private void RequireViewReferences()
    {
        if (_nameText == null || _stateText == null || _scoreText == null || _selectButton == null)
        {
            throw new InvalidOperationException("WarehouseItemRowView requires all UI references to be assigned.");
        }
    }
}
}