using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{

public sealed class MapSceneRoot : MonoBehaviour, ISceneModule<MapRequest, MapResult>
{
    [SerializeField] private RectTransform? _locationsContainer;
    [SerializeField] private MapLocationRowView? _locationRowTemplate;
    [SerializeField] private Text? _emptyText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Button? _returnButton;

    private readonly TaskCompletionSource<MapResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<MapLocationRowView> _rows = new();
    private SceneModuleContext? _context;
    private MapRequest? _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => MapSceneId.Value;

    public Task<MapResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, MapRequest request)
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
            throw new InvalidOperationException("The map scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The map scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _locationRowTemplate!.gameObject.SetActive(false);
        _emptyText!.gameObject.SetActive(_request.Locations.Count == 0);
        _emptyText.text = "No locations are available.";
        _feedbackText!.text = "Select a quarry location and stone material.";

        foreach (var location in _request.Locations)
        {
            MapSelectionRules.EnsureValid(location);
            var row = Instantiate(_locationRowTemplate, _locationsContainer);
            row.name = $"LocationRow-{location.LocationId}";
            row.Bind(location, () => OnLocationSelected(location));
            row.SetInteractable(location.IsUnlocked && _request.CurrentStamina >= location.StaminaCost);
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

    private void OnLocationSelected(MapLocationSnapshot location)
    {
        if (!_started || _disposed || _request == null)
        {
            return;
        }

        MapSelectionRules.EnsureSelectable(_request, location);
        if (TryComplete(MapResult.TravelRequested(location.LocationId)))
        {
            _feedbackText!.text = $"Selected: {location.DisplayName}";
        }
    }

    private void OnReturnRequested()
    {
        if (_started && !_disposed && TryComplete(MapResult.Cancelled()))
        {
            _feedbackText!.text = "Map selection cancelled.";
        }
    }

    private bool TryComplete(MapResult result)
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
        if (_locationsContainer == null || _locationRowTemplate == null || _emptyText == null ||
            _feedbackText == null || _returnButton == null)
        {
            throw new InvalidOperationException("MapSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(MapSceneRoot));
        }
    }
}
}