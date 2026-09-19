using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.PolishingWaxing
{

public sealed class PolishingWaxingSceneRoot : MonoBehaviour, ISceneModule<PolishingWaxingRequest, PolishingWaxingResult>
{
    [SerializeField] private Text? _routeText;
    [SerializeField] private Text? _processText;
    [SerializeField] private Text? _scoreText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Button? _surfacePolishButton;
    [SerializeField] private Button? _edgeRefinementButton;
    [SerializeField] private Button? _applyWaxButton;
    [SerializeField] private Button? _finishButton;
    [SerializeField] private Button? _returnButton;

    private readonly PolishingWaxingScoreRules _rules = new();
    private readonly TaskCompletionSource<PolishingWaxingResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext? _context;
    private PolishingWaxingRequest? _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => PolishingWaxingSceneId.Value;

    public Task<PolishingWaxingResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));

        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, PolishingWaxingRequest request)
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
            throw new InvalidOperationException("The polishing and waxing scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The polishing and waxing scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;

        _routeText!.text = $"Design: {_request.DesignDisplayName}";
        _processText!.text = $"Start Step: {_request.StartStep}";
        _feedbackText!.text = "Complete each polishing and waxing operation once.";

        _surfacePolishButton!.onClick.AddListener(OnSurfacePolishRequested);
        _edgeRefinementButton!.onClick.AddListener(OnEdgeRefinementRequested);
        _applyWaxButton!.onClick.AddListener(OnApplyWaxRequested);
        _finishButton!.onClick.AddListener(OnFinishRequested);
        _returnButton!.onClick.AddListener(OnReturnRequested);

        RefreshView();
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

        if (_surfacePolishButton != null)
        {
            _surfacePolishButton.onClick.RemoveListener(OnSurfacePolishRequested);
        }

        if (_edgeRefinementButton != null)
        {
            _edgeRefinementButton.onClick.RemoveListener(OnEdgeRefinementRequested);
        }

        if (_applyWaxButton != null)
        {
            _applyWaxButton.onClick.RemoveListener(OnApplyWaxRequested);
        }

        if (_finishButton != null)
        {
            _finishButton.onClick.RemoveListener(OnFinishRequested);
        }

        if (_returnButton != null)
        {
            _returnButton.onClick.RemoveListener(OnReturnRequested);
        }
    }

    private void OnSurfacePolishRequested() => ApplyOperation(PolishingWaxingOperation.SurfacePolish, "Surface Polish");

    private void OnEdgeRefinementRequested() => ApplyOperation(PolishingWaxingOperation.EdgeRefinement, "Edge Refinement");

    private void OnApplyWaxRequested() => ApplyOperation(PolishingWaxingOperation.ApplyWax, "Apply Wax");

    private void ApplyOperation(PolishingWaxingOperation operation, string displayName)
    {
        if (!_started || _disposed || _completion.Task.IsCompleted)
        {
            return;
        }

        if (_rules.TryApply(operation))
        {
            _feedbackText!.text = $"{displayName} completed.";
        }

        RefreshView();
    }

    private void OnFinishRequested()
    {
        if (!_started || _disposed || _completion.Task.IsCompleted)
        {
            return;
        }

        if (!_rules.TryFinish(out var score))
        {
            _feedbackText!.text = "Complete all three operations before finishing.";
            RefreshView();
            return;
        }

        TryComplete(_request!.StartStep == InkStone.SceneModules.Contracts.Common.ProductionStep.Polishing
            ? PolishingWaxingResult.CompletedBoth(score, score)
            : PolishingWaxingResult.CompletedWaxing(score));
    }

    private void OnReturnRequested()
    {
        if (_started && !_disposed)
        {
            TryComplete(PolishingWaxingResult.Cancelled());
        }
    }

    private void TryComplete(PolishingWaxingResult result)
    {
        if (_completion.TrySetResult(result))
        {
            SetAllButtonsInteractable(false);
        }
    }

    private void RefreshView()
    {
        _scoreText!.text = $"Score: {_rules.Score}";
        _surfacePolishButton!.interactable = !_rules.IsCompleted(PolishingWaxingOperation.SurfacePolish);
        _edgeRefinementButton!.interactable = !_rules.IsCompleted(PolishingWaxingOperation.EdgeRefinement);
        _applyWaxButton!.interactable = !_rules.IsCompleted(PolishingWaxingOperation.ApplyWax);
        _finishButton!.interactable = _rules.CanFinish;
        _returnButton!.interactable = true;
    }

    private void SetAllButtonsInteractable(bool interactable)
    {
        _surfacePolishButton!.interactable = interactable;
        _edgeRefinementButton!.interactable = interactable;
        _applyWaxButton!.interactable = interactable;
        _finishButton!.interactable = interactable;
        _returnButton!.interactable = interactable;
    }

    private void RequireViewReferences()
    {
        if (_routeText == null ||
            _processText == null ||
            _scoreText == null ||
            _feedbackText == null ||
            _surfacePolishButton == null ||
            _edgeRefinementButton == null ||
            _applyWaxButton == null ||
            _finishButton == null ||
            _returnButton == null)
        {
            throw new InvalidOperationException("PolishingWaxingSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PolishingWaxingSceneRoot));
        }
    }
}
}