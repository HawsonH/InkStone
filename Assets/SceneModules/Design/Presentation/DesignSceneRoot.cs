using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Design.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design
{

public sealed class DesignSceneRoot : MonoBehaviour, ISceneModule<DesignRequest, DesignResult>
{
    [SerializeField]
    private Text? _shapeText;

    [SerializeField]
    private Text? _materialText;

    [SerializeField]
    private Text? _gradeText;

    [SerializeField]
    private Text? _classicRouteNameText;

    [SerializeField]
    private Text? _classicRouteDescriptionText;

    [SerializeField]
    private Button? _classicRouteButton;

    [SerializeField]
    private Text? _landscapeRouteNameText;

    [SerializeField]
    private Text? _landscapeRouteDescriptionText;

    [SerializeField]
    private Button? _landscapeRouteButton;

    [SerializeField]
    private Button? _returnButton;

    private readonly TaskCompletionSource<DesignResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext? _context;
    private DesignRequest? _request;
    private DesignRoute? _classicRoute;
    private DesignRoute? _landscapeRoute;
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _disposed;

    public SceneId Id => DesignSceneId.Value;

    public Task<DesignResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        ThrowIfDisposed();
        _context = context ?? throw new ArgumentNullException(nameof(context));

        if (context.SceneId != Id)
        {
            throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(context));
        }
    }

    public void Initialize(SceneModuleContext context, DesignRequest request)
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
            throw new InvalidOperationException("The design scene must be fully initialized before Start().");
        }

        if (_started)
        {
            throw new InvalidOperationException("The design scene can only be started once.");
        }

        RequireViewReferences();
        RequireRoutes();
        _started = true;

        _shapeText!.text = $"Shape: {_request.Stone.Shape}";
        _materialText!.text = $"Material: {_request.Stone.Material}";
        _gradeText!.text = $"Grade: {_request.Stone.Grade}";
        PresentRoute(_classicRoute!, _classicRouteNameText!, _classicRouteDescriptionText!);
        PresentRoute(_landscapeRoute!, _landscapeRouteNameText!, _landscapeRouteDescriptionText!);

        _classicRouteButton!.onClick.AddListener(OnClassicRouteSelected);
        _landscapeRouteButton!.onClick.AddListener(OnLandscapeRouteSelected);
        _returnButton!.onClick.AddListener(OnReturnRequested);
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

        if (_classicRouteButton != null)
        {
            _classicRouteButton.onClick.RemoveListener(OnClassicRouteSelected);
        }

        if (_landscapeRouteButton != null)
        {
            _landscapeRouteButton.onClick.RemoveListener(OnLandscapeRouteSelected);
        }

        if (_returnButton != null)
        {
            _returnButton.onClick.RemoveListener(OnReturnRequested);
        }
    }

    private void OnClassicRouteSelected()
    {
        if (_classicRoute != null)
        {
            TryComplete(DesignResult.Succeeded(_classicRoute));
        }
    }

    private void OnLandscapeRouteSelected()
    {
        if (_landscapeRoute != null)
        {
            TryComplete(DesignResult.Succeeded(_landscapeRoute));
        }
    }

    private void OnReturnRequested()
    {
        TryComplete(DesignResult.Cancelled());
    }

    private void TryComplete(DesignResult result)
    {
        if (!_started || _disposed)
        {
            return;
        }

        if (_completion.TrySetResult(result))
        {
            _classicRouteButton!.interactable = false;
            _landscapeRouteButton!.interactable = false;
            _returnButton!.interactable = false;
        }
    }

    private void RequireRoutes()
    {
        if (DesignRouteCatalog.All.Count != 2)
        {
            throw new InvalidOperationException("The Design MVP requires exactly two routes.");
        }

        _classicRoute = DesignRouteCatalog.All[0];
        _landscapeRoute = DesignRouteCatalog.All[1];
    }

    private void RequireViewReferences()
    {
        if (_shapeText == null ||
            _materialText == null ||
            _gradeText == null ||
            _classicRouteNameText == null ||
            _classicRouteDescriptionText == null ||
            _classicRouteButton == null ||
            _landscapeRouteNameText == null ||
            _landscapeRouteDescriptionText == null ||
            _landscapeRouteButton == null ||
            _returnButton == null)
        {
            throw new InvalidOperationException("DesignSceneRoot requires all UI references to be assigned.");
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(DesignSceneRoot));
        }
    }

    private static void PresentRoute(DesignRoute route, Text nameText, Text descriptionText)
    {
        nameText.text = route.DisplayName;
        descriptionText.text = route.Description;
    }
}
}