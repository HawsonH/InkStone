using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Quarry.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Quarry
{

public sealed class QuarrySceneRoot : MonoBehaviour, ISceneModule<QuarryRequest, QuarryResult>
{
    [SerializeField]
    private Text? _staminaText;

    [SerializeField]
    private Text? _feedbackText;

    [SerializeField]
    private Button? _quarryButton;

    [SerializeField]
    private Button? _cancelButton;

    private readonly QuarryRules _rules = new();
    private TaskCompletionSource<QuarryResult> _completion = CreateCompletionSource();
    private SceneModuleContext? _context;
    private QuarryRequest? _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => QuarrySceneId.Value;

    public Task<QuarryResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));

        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, QuarryRequest request)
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
            throw new InvalidOperationException("The quarry scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The quarry scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _staminaText!.text = $"Stamina: {_request.CurrentStamina} / Cost: {_request.StaminaCost}";
        _feedbackText!.text = "Select Quarry to obtain a stone, or Return to cancel.";
        _quarryButton!.interactable = true;
        _quarryButton.onClick.AddListener(OnQuarryRequested);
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

        if (_quarryButton != null)
        {
            _quarryButton.onClick.RemoveListener(OnQuarryRequested);
        }

        if (_cancelButton != null)
        {
            _cancelButton.onClick.RemoveListener(OnCancelRequested);
        }
    }

    private void OnQuarryRequested()
    {
        if (!_started || _disposed || _request == null)
        {
            return;
        }

        if (!_rules.CanQuarry(_request))
        {
            _feedbackText!.text = "Not enough stamina to quarry at this location.";
            _quarryButton!.interactable = false;
            return;
        }

        TryComplete(QuarryResult.Succeeded(_rules.CreateStone(_request)));
    }

    private void OnCancelRequested()
    {
        if (_started && !_disposed)
        {
            TryComplete(QuarryResult.Cancelled());
        }
    }

    private void TryComplete(QuarryResult result)
    {
        if (_completion.TrySetResult(result))
        {
            _quarryButton!.interactable = false;
            _cancelButton!.interactable = false;
        }
    }

    private void RequireViewReferences()
    {
        if (_staminaText == null || _feedbackText == null || _quarryButton == null || _cancelButton == null)
        {
            throw new InvalidOperationException("QuarrySceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(QuarrySceneRoot));
        }
    }

    private static TaskCompletionSource<QuarryResult> CreateCompletionSource() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
}
