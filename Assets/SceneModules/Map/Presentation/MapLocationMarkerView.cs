using System;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{

/// <summary>Editable map marker prefab. It contains no location business data.</summary>
public sealed class MapLocationMarkerView : MonoBehaviour, IDisposable
{
    [SerializeField] private string _locationId;
    [SerializeField] private Button _button;
    [SerializeField] private Image _anchor;
    [SerializeField] private Image _icon;
    [SerializeField] private Outline _selectionOutline;

    private Action _onSelected;

    public RectTransform RectTransform => (RectTransform)transform;
    public string LocationId => _locationId;
    public bool HasAnchorAndIcon => _anchor != null && _button != null && _icon != null;

    public bool MatchesLocation(string locationId) =>
        string.Equals(_locationId, locationId, StringComparison.Ordinal);

    public void SetEditorPreview(Sprite icon)
    {
        if (_anchor != null) _anchor.color = AnchorColor;
        if (_icon == null) return;
        _icon.sprite = icon;
        _icon.color = Color.white;
        _icon.preserveAspect = true;
    }

    public void Bind(Sprite icon, bool interactable, Action onSelected)
    {
        if (_button == null || _anchor == null || _icon == null)
        {
            throw new InvalidOperationException("MapLocationMarkerView requires anchor, button and icon references.");
        }

        Dispose();
        _anchor.color = AnchorColor;
        _icon.sprite = icon;
        _icon.color = Color.white;
        _icon.preserveAspect = true;
        _button.interactable = interactable;
        _onSelected = onSelected ?? throw new ArgumentNullException(nameof(onSelected));
        _button.onClick.AddListener(NotifySelected);
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (_selectionOutline != null)
        {
            _selectionOutline.enabled = selected;
        }

        if (_icon != null)
        {
            _icon.transform.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
        }
    }

    public void Dispose()
    {
        if (_button != null) _button.onClick.RemoveListener(NotifySelected);
        _onSelected = null;
    }

    private void NotifySelected() => _onSelected?.Invoke();

    private static Color AnchorColor => new(.82f, .25f, .13f, 1f);
}
}
