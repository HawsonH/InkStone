using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Carving
{

public sealed class CarvingSceneRoot : MonoBehaviour, ISceneModule<CarvingRequest, CarvingResult>
{
    [SerializeField]
    private Text? _routeText;

    [SerializeField]
    private Text? _processText;

    [SerializeField]
    private Text? _scoreText;

    [SerializeField]
    private Text? _feedbackText;

    [SerializeField]
    private Button? _outlineCarvingButton;

    [SerializeField]
    private Button? _detailCarvingButton;

    [SerializeField]
    private Button? _polishEdgesButton;

    [SerializeField]
    private Button? _finishButton;

    [SerializeField]
    private Button? _returnButton;

    private readonly CarvingScoreRules _rules = new();
    private readonly TaskCompletionSource<CarvingResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext? _context;
    private CarvingRequest? _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => CarvingSceneId.Value;

    public Task<CarvingResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));

        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, CarvingRequest request)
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
            throw new InvalidOperationException("The carving scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The carving scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;

        _routeText!.text = $"Route: {_request.Process.RouteDisplayName}";
        _processText!.text = $"Process: {_request.Process.ProcessName}";
        _feedbackText!.text = "Complete each carving operation once.";

        _outlineCarvingButton!.onClick.AddListener(OnOutlineCarvingRequested);
        _detailCarvingButton!.onClick.AddListener(OnDetailCarvingRequested);
        _polishEdgesButton!.onClick.AddListener(OnPolishEdgesRequested);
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

        if (_outlineCarvingButton != null)
        {
            _outlineCarvingButton.onClick.RemoveListener(OnOutlineCarvingRequested);
        }

        if (_detailCarvingButton != null)
        {
            _detailCarvingButton.onClick.RemoveListener(OnDetailCarvingRequested);
        }

        if (_polishEdgesButton != null)
        {
            _polishEdgesButton.onClick.RemoveListener(OnPolishEdgesRequested);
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

    private void OnOutlineCarvingRequested() => ApplyOperation(CarvingOperation.OutlineCarving, "Outline Carving");

    private void OnDetailCarvingRequested() => ApplyOperation(CarvingOperation.DetailCarving, "Detail Carving");

    private void OnPolishEdgesRequested() => ApplyOperation(CarvingOperation.PolishEdges, "Polish Edges");

    private void ApplyOperation(CarvingOperation operation, string displayName)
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

        TryComplete(CarvingResult.Succeeded(score));
    }

    private void OnReturnRequested()
    {
        if (_started && !_disposed)
        {
            TryComplete(CarvingResult.Cancelled());
        }
    }

    private void TryComplete(CarvingResult result)
    {
        if (_completion.TrySetResult(result))
        {
            SetAllButtonsInteractable(false);
        }
    }

    private void RefreshView()
    {
        _scoreText!.text = $"Score: {_rules.Score}";
        _outlineCarvingButton!.interactable = !_rules.IsCompleted(CarvingOperation.OutlineCarving);
        _detailCarvingButton!.interactable = !_rules.IsCompleted(CarvingOperation.DetailCarving);
        _polishEdgesButton!.interactable = !_rules.IsCompleted(CarvingOperation.PolishEdges);
        _finishButton!.interactable = _rules.CanFinish;
        _returnButton!.interactable = true;
    }

    private void SetAllButtonsInteractable(bool interactable)
    {
        _outlineCarvingButton!.interactable = interactable;
        _detailCarvingButton!.interactable = interactable;
        _polishEdgesButton!.interactable = interactable;
        _finishButton!.interactable = interactable;
        _returnButton!.interactable = interactable;
    }

    private void RequireViewReferences()
    {
        if (_routeText == null ||
            _processText == null ||
            _scoreText == null ||
            _feedbackText == null ||
            _outlineCarvingButton == null ||
            _detailCarvingButton == null ||
            _polishEdgesButton == null ||
            _finishButton == null ||
            _returnButton == null)
        {
            throw new InvalidOperationException("CarvingSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(CarvingSceneRoot));
        }
    }
}
}