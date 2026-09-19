using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home
{

public sealed class HomeSceneRoot : MonoBehaviour, ISceneModule<HomeRequest, HomeResult>
{
    [SerializeField] private Text _titleText = null!;
    [SerializeField] private Text _subtitleText = null!;
    [SerializeField] private Text _instructionsText = null!;
    [SerializeField] private Text _feedbackText = null!;
    [SerializeField] private Button _enterMapButton = null!;
    [SerializeField] private Button _openWarehouseButton = null!;
    [SerializeField] private Button _exitGameButton = null!;

    private readonly TaskCompletionSource<HomeResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext _context = null!;
    private HomeRequest _request = null!;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => HomeSceneId.Value;

    public Task<HomeResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, HomeRequest request)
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
            throw new InvalidOperationException("The home scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The home scene can only be started once.");
        }

        RequireViewReferences();
        _started = true;
        _titleText!.text = "InkStone";
        _subtitleText!.text =
            $"体力：{_request.CurrentStamina}/{_request.MaximumStamina}　铜钱：{_request.Coins}　待办订单：{_request.PendingOrderCount}";
        _instructionsText!.text = "选择接下来要进行的活动。";
        _feedbackText!.text = string.Empty;
        SetButtonsInteractable(true);
        _enterMapButton!.onClick.AddListener(OnOpenMapRequested);
        _openWarehouseButton!.onClick.AddListener(OnOpenWarehouseRequested);
        _exitGameButton!.onClick.AddListener(OnQuitRequested);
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
        if (_enterMapButton != null)
        {
            _enterMapButton.onClick.RemoveListener(OnOpenMapRequested);
        }

        if (_openWarehouseButton != null)
        {
            _openWarehouseButton.onClick.RemoveListener(OnOpenWarehouseRequested);
        }

        if (_exitGameButton != null)
        {
            _exitGameButton.onClick.RemoveListener(OnQuitRequested);
        }
    }

    private void OnOpenMapRequested()
    {
        Complete(HomeResult.OpenMap(), "Selected action: Open Map.");
    }

    private void OnOpenWarehouseRequested()
    {
        Complete(HomeResult.OpenWarehouse(), "Selected action: Open Warehouse.");
    }

    private void OnQuitRequested()
    {
        Complete(HomeResult.QuitRequested(), "Selected action: Quit Requested.");
    }

    private void Complete(HomeResult result, string feedback)
    {
        if (!_started || _disposed || !_completion.TrySetResult(result))
        {
            return;
        }

        _feedbackText!.text = feedback;
        SetButtonsInteractable(false);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        _enterMapButton!.interactable = interactable;
        _openWarehouseButton!.interactable = interactable;
        _exitGameButton!.interactable = interactable;
    }

    private void RequireViewReferences()
    {
        if (_titleText == null || _subtitleText == null || _instructionsText == null || _feedbackText == null ||
            _enterMapButton == null || _openWarehouseButton == null || _exitGameButton == null)
        {
            throw new InvalidOperationException("HomeSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(HomeSceneRoot));
        }
    }
}
}