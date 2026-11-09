using System;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{

public sealed class MapLocationRowView : MonoBehaviour, IDisposable
{
    [SerializeField] private Text? _nameText;
    [SerializeField] private Text? _descriptionText;
    [SerializeField] private Text? _materialText;
    [SerializeField] private Button? _selectButton;

    private Action? _onSelected;

    public Button SelectButton => _selectButton ??
        throw new InvalidOperationException("Map location row requires a Select button.");

    public void Bind(MapLocationSnapshot location, Action onSelected)
    {
        if (location == null)
        {
            throw new ArgumentNullException(nameof(location));
        }

        RequireViewReferences();
        Dispose();
        InkStone.Shared.LocalizedText.Set(_nameText!, location.DisplayName);
        InkStone.Shared.LocalizedText.Set(_descriptionText!, location.Description);
        InkStone.Shared.LocalizedText.Set(_materialText!, "石材：{0}", location.MaterialDisplayName);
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
        if (_nameText == null || _descriptionText == null || _materialText == null || _selectButton == null)
        {
            throw new InvalidOperationException("MapLocationRowView requires all UI references to be assigned.");
        }
    }
}
}
