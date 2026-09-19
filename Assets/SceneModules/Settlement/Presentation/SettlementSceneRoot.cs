using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settlement.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settlement
{

public sealed class SettlementSceneRoot : MonoBehaviour, ISceneModule<SettlementRequest, SettlementResult>
{
    [SerializeField] private Text? _routeText;
    [SerializeField] private Text? _scoreBreakdownText;
    [SerializeField] private Text? _totalScoreText;
    [SerializeField] private Text? _feedbackText;
    [SerializeField] private Button? _confirmButton;
    [SerializeField] private Button? _cancelButton;

    private readonly TaskCompletionSource<SettlementResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext? _context;
    private SettlementRequest? _request;
    private FinishedInkstone? _finishedInkstone;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => SettlementSceneId.Value;

    public Task<SettlementResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));

        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, SettlementRequest request)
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
            throw new InvalidOperationException("The settlement scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The settlement scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _finishedInkstone = SettlementCalculator.Settle(_request, Guid.NewGuid().ToString("N"));

        _routeText!.text = $"Finished Inkstone: {_finishedInkstone.DisplayName}\nRoute: {_finishedInkstone.RouteDisplayName}";
        _scoreBreakdownText!.text = BuildScoreBreakdown(_finishedInkstone);
        _totalScoreText!.text = $"Total Score: {_finishedInkstone.TotalScore}";
        _feedbackText!.text = "Review the result, then confirm or cancel settlement.";

        _confirmButton!.onClick.AddListener(OnConfirmRequested);
        _cancelButton!.onClick.AddListener(OnCancelRequested);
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

        if (_cancelButton != null)
        {
            _cancelButton.onClick.RemoveListener(OnCancelRequested);
        }
    }

    private void OnConfirmRequested()
    {
        if (_started && !_disposed && _finishedInkstone != null)
        {
            TryComplete(SettlementResult.Succeeded(_finishedInkstone));
        }
    }

    private void OnCancelRequested()
    {
        if (_started && !_disposed)
        {
            TryComplete(SettlementResult.Cancelled());
        }
    }

    private void TryComplete(SettlementResult result)
    {
        if (_completion.TrySetResult(result))
        {
            _confirmButton!.interactable = false;
            _cancelButton!.interactable = false;
        }
    }

    private static string BuildScoreBreakdown(FinishedInkstone finishedInkstone)
    {
        var builder = new StringBuilder($"Stone Base Score: {finishedInkstone.StoneBaseScore}");
        foreach (var processScore in finishedInkstone.ProcessScores)
        {
            builder.Append($"\n{processScore.ProcessName}: {processScore.Score}");
        }

        return builder.ToString();
    }

    private void RequireViewReferences()
    {
        if (_routeText == null ||
            _scoreBreakdownText == null ||
            _totalScoreText == null ||
            _feedbackText == null ||
            _confirmButton == null ||
            _cancelButton == null)
        {
            throw new InvalidOperationException("SettlementSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SettlementSceneRoot));
        }
    }
}
}