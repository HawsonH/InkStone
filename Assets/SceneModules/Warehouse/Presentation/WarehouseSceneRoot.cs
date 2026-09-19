using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{

public sealed class WarehouseSceneRoot : MonoBehaviour, ISceneModule<WarehouseRequest, WarehouseResult>
{
    [SerializeField] private RectTransform? _itemsContainer;
    [SerializeField] private WarehouseItemRowView? _itemRowTemplate;
    [SerializeField] private Text? _emptyText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Button? _returnButton;

    private readonly TaskCompletionSource<WarehouseResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<WarehouseItemRowView> _rows = new();
    private SceneModuleContext? _context;
    private WarehouseRequest? _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => WarehouseSceneId.Value;

    public Task<WarehouseResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, WarehouseRequest request)
    {
        ThrowIfDisposed();
        if (!ReferenceEquals(_context, context))
        {
            throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        }

        _request = request ?? throw new ArgumentNullException(nameof(request));
        _initialized = true;
    }

    void ISceneModule.Start()
    {
        ThrowIfDisposed();
        if (!_initialized || _context == null || _request == null)
        {
            throw new InvalidOperationException("The warehouse scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The warehouse scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _itemRowTemplate!.gameObject.SetActive(false);
        _emptyText!.gameObject.SetActive(_request.Items.Count == 0);
        _emptyText.text = "Warehouse is empty.";
        _feedbackText!.text = "Select an item or return without selecting.";

        foreach (var item in _request.Items)
        {
            var row = Instantiate(_itemRowTemplate, _itemsContainer);
            row.name = $"ItemRow-{item.ItemId}";
            row.Bind(item, () => OnItemSelected(item));
            row.gameObject.SetActive(true);
            _rows.Add(row);
        }

        _returnButton!.interactable = true;
        _returnButton.onClick.AddListener(OnReturnRequested);
        _cancellationRegistration = _context.CancellationToken.Register(Dispose);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _cancellationRegistration.Dispose();
        if (_returnButton != null)
        {
            _returnButton.onClick.RemoveListener(OnReturnRequested);
        }

        foreach (var row in _rows)
        {
            if (row != null)
            {
                row.Dispose();
            }
        }
    }

    private void OnItemSelected(WarehouseItemSnapshot item)
    {
        if (!_started || _disposed || _request == null)
        {
            return;
        }

        WarehouseSelectionRules.EnsureSelectable(_request, item);
        if (TryComplete(WarehouseResult.ItemSelected(item.ItemId, item.Kind)))
        {
            _feedbackText!.text = $"Selected: {item.DisplayName}";
        }
    }

    private void OnReturnRequested()
    {
        if (_started && !_disposed)
        {
            if (TryComplete(WarehouseResult.Cancelled()))
            {
                _feedbackText!.text = "Warehouse selection cancelled.";
            }
        }
    }

    private bool TryComplete(WarehouseResult result)
    {
        if (!_completion.TrySetResult(result))
        {
            return false;
        }

        foreach (var row in _rows)
        {
            row.SetInteractable(false);
        }

        _returnButton!.interactable = false;
        return true;
    }

    private void RequireViewReferences()
    {
        if (_itemsContainer == null || _itemRowTemplate == null || _emptyText == null ||
            _feedbackText == null || _returnButton == null)
        {
            throw new InvalidOperationException("WarehouseSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(WarehouseSceneRoot));
        }
    }
}
}