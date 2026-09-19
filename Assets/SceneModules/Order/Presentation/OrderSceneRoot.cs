using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{

public sealed class OrderSceneRoot : MonoBehaviour, ISceneModule<OrderRequest, OrderResult>
{
    [SerializeField] private RectTransform? _ordersContainer;
    [SerializeField] private OrderItemRowView? _orderRowTemplate;
    [SerializeField] private RectTransform? _inkstonesContainer;
    [SerializeField] private OrderInkstoneRowView? _inkstoneRowTemplate;
    [SerializeField] private Text? _selectedOrderText;
    [SerializeField] private Text? _selectedInkstoneText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Text? _emptyOrdersText;
    [SerializeField] private Text? _emptyInkstonesText;
    [SerializeField] private Button? _confirmButton;
    [SerializeField] private Button? _returnButton;

    private readonly TaskCompletionSource<OrderResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<OrderItemRowView> _orderRows = new();
    private readonly List<OrderInkstoneRowView> _inkstoneRows = new();
    private SceneModuleContext? _context;
    private OrderRequest? _request;
    private OrderOfferSnapshot? _selectedOrder;
    private OrderFinishedInkstoneSnapshot? _selectedInkstone;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => OrderSceneId.Value;
    public Task<OrderResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, OrderRequest request)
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
            throw new InvalidOperationException("The order scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The order scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _orderRowTemplate!.gameObject.SetActive(false);
        _inkstoneRowTemplate!.gameObject.SetActive(false);
        _emptyOrdersText!.text = "No orders available.";
        _emptyOrdersText.gameObject.SetActive(_request.Orders.Count == 0);
        _emptyInkstonesText!.text = "No finished inkstones available.";
        _emptyInkstonesText.gameObject.SetActive(_request.AvailableFinishedInkstones.Count == 0);
        _selectedOrderText!.text = "Selected Order: None";
        _selectedInkstoneText!.text = "Selected Inkstone: None";
        _feedbackText!.text = "Select an order and a finished inkstone, then confirm delivery.";

        foreach (var order in _request.Orders)
        {
            var row = Instantiate(_orderRowTemplate, _ordersContainer);
            row.name = $"OrderRow-{order.Id}";
            row.Bind(order, () => SelectOrder(order));
            row.gameObject.SetActive(true);
            _orderRows.Add(row);
        }

        foreach (var inkstone in _request.AvailableFinishedInkstones)
        {
            var row = Instantiate(_inkstoneRowTemplate, _inkstonesContainer);
            row.name = $"InkstoneRow-{inkstone.Id}";
            row.Bind(inkstone, () => SelectInkstone(inkstone));
            row.gameObject.SetActive(true);
            _inkstoneRows.Add(row);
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

        foreach (var row in _orderRows)
        {
            if (row != null) row.Dispose();
        }

        foreach (var row in _inkstoneRows)
        {
            if (row != null) row.Dispose();
        }
    }

    private void SelectOrder(OrderOfferSnapshot order)
    {
        if (!CanInteract()) return;
        _selectedOrder = order;
        _selectedOrderText!.text = $"Selected Order: {order.DisplayName}";
        _feedbackText!.text = "Order selected.";
    }

    private void SelectInkstone(OrderFinishedInkstoneSnapshot inkstone)
    {
        if (!CanInteract()) return;
        _selectedInkstone = inkstone;
        _selectedInkstoneText!.text = $"Selected Inkstone: {inkstone.DisplayName}";
        _feedbackText!.text = "Finished inkstone selected.";
    }

    private void OnConfirmRequested()
    {
        if (!CanInteract()) return;
        if (_selectedOrder == null)
        {
            _feedbackText!.text = "Select an order first.";
            return;
        }

        if (_selectedInkstone == null)
        {
            _feedbackText!.text = "Select a finished inkstone first.";
            return;
        }

        if (!string.Equals(_selectedOrder.Requirement.RequiredRouteId, _selectedInkstone.RouteId, StringComparison.Ordinal))
        {
            _feedbackText!.text = "The selected inkstone does not meet this order requirement. Required route: " +
                                  $"{_selectedOrder.Requirement.RequiredRouteDisplayName}; selected route: {_selectedInkstone.RouteDisplayName}.";
            return;
        }

        if (_selectedInkstone.TotalScore < _selectedOrder.Requirement.MinimumScore)
        {
            _feedbackText!.text = "The selected inkstone does not meet this order requirement. " +
                                  $"Required score: {_selectedOrder.Requirement.MinimumScore}; selected score: {_selectedInkstone.TotalScore}.";
            return;
        }

        if (TryComplete(OrderResult.Succeeded(_selectedOrder, _selectedInkstone)))
        {
            _feedbackText!.text = "Delivery confirmed.";
        }
    }

    private void OnReturnRequested()
    {
        if (CanInteract() && TryComplete(OrderResult.Cancelled()))
        {
            _feedbackText!.text = "Order delivery cancelled.";
        }
    }

    private bool TryComplete(OrderResult result)
    {
        if (!_completion.TrySetResult(result)) return false;
        foreach (var row in _orderRows) row.SetInteractable(false);
        foreach (var row in _inkstoneRows) row.SetInteractable(false);
        _confirmButton!.interactable = false;
        _returnButton!.interactable = false;
        return true;
    }

    private bool CanInteract() => _started && !_disposed && !_completion.Task.IsCompleted;

    private void RequireViewReferences()
    {
        if (_ordersContainer == null || _orderRowTemplate == null || _inkstonesContainer == null ||
            _inkstoneRowTemplate == null || _selectedOrderText == null || _selectedInkstoneText == null ||
            _feedbackText == null || _emptyOrdersText == null || _emptyInkstonesText == null ||
            _confirmButton == null || _returnButton == null)
        {
            throw new InvalidOperationException("OrderSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(OrderSceneRoot));
    }
}
}