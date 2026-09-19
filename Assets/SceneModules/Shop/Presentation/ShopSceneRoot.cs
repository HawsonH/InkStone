using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{

public sealed class ShopSceneRoot : MonoBehaviour, ISceneModule<ShopRequest, ShopResult>
{
    [SerializeField] private RectTransform? _inkstonesContainer;
    [SerializeField] private ShopFinishedInkstoneRowView? _inkstoneRowTemplate;
    [SerializeField] private Text? _selectedInkstoneText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Text? _emptyInkstonesText;
    [SerializeField] private Button? _confirmButton;
    [SerializeField] private Button? _returnButton;

    private readonly TaskCompletionSource<ShopResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<ShopFinishedInkstoneRowView> _rows = new();
    private SceneModuleContext? _context;
    private ShopRequest? _request;
    private ShopFinishedInkstoneSnapshot? _selectedInkstone;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => ShopSceneId.Value;
    public Task<ShopResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, ShopRequest request)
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
            throw new InvalidOperationException("The shop scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The shop scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _inkstoneRowTemplate!.gameObject.SetActive(false);
        _emptyInkstonesText!.text = "No finished inkstones available for sale.";
        _emptyInkstonesText.gameObject.SetActive(_request.SellableFinishedInkstones.Count == 0);
        _selectedInkstoneText!.text = "Selected Inkstone: None";
        _feedbackText!.text = "Select a finished inkstone, then confirm the sale request.";

        foreach (var inkstone in _request.SellableFinishedInkstones)
        {
            var row = Instantiate(_inkstoneRowTemplate, _inkstonesContainer);
            row.name = $"FinishedInkstoneRow-{inkstone.Id}";
            row.Bind(inkstone, () => SelectInkstone(inkstone));
            row.gameObject.SetActive(true);
            _rows.Add(row);
        }

        _confirmButton!.interactable = true;
        _returnButton!.interactable = true;
        _confirmButton.onClick.AddListener(OnConfirmRequested);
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
        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveListener(OnConfirmRequested);
        }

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

    private void SelectInkstone(ShopFinishedInkstoneSnapshot inkstone)
    {
        if (!CanInteract())
        {
            return;
        }

        _selectedInkstone = inkstone;
        _selectedInkstoneText!.text =
            $"Selected Inkstone: {inkstone.DisplayName} | Route: {inkstone.RouteDisplayName} | " +
            $"Total Score: {inkstone.TotalScore} | Sale Price: {inkstone.SalePrice} {inkstone.CurrencyDisplayName}";
        _feedbackText!.text = "Finished inkstone selected. Confirm to submit a sale request.";
    }

    private void OnConfirmRequested()
    {
        if (!CanInteract())
        {
            return;
        }

        if (_selectedInkstone == null)
        {
            _feedbackText!.text = "Select a finished inkstone first.";
            return;
        }

        if (TryComplete(ShopResult.SaleRequested(_selectedInkstone)))
        {
            _feedbackText!.text = "Sale request submitted.";
        }
    }

    private void OnReturnRequested()
    {
        if (CanInteract())
        {
            TryComplete(ShopResult.Cancelled());
        }
    }

    private bool TryComplete(ShopResult result)
    {
        if (!_completion.TrySetResult(result))
        {
            return false;
        }

        foreach (var row in _rows)
        {
            row.SetInteractable(false);
        }

        _confirmButton!.interactable = false;
        _returnButton!.interactable = false;
        return true;
    }

    private bool CanInteract() => _started && !_disposed && !_completion.Task.IsCompleted;

    private void RequireViewReferences()
    {
        if (_inkstonesContainer == null || _inkstoneRowTemplate == null || _selectedInkstoneText == null ||
            _feedbackText == null || _emptyInkstonesText == null ||
            _confirmButton == null || _returnButton == null)
        {
            throw new InvalidOperationException("ShopSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(ShopSceneRoot));
        }
    }
}
}