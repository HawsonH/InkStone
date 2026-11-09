using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.Global.Tests.Navigation
{

public sealed class SceneNavigatorTests
{
    private const string Location = "Tests/SceneNavigator";
    private static readonly SceneId TestSceneId = new("module.test");

    [Test]
    public async Task NavigateAsync_CompletesAndCleansUpInRequiredOrder()
    {
        var scene = SceneManager.CreateScene("SceneNavigatorSuccess");
        var rootObject = new GameObject("TestSceneRoot");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var module = rootObject.AddComponent<TestSceneModule>();
        module.Configure(TestSceneId, completeOnStart: true);

        var loader = new FakeSceneLoader(scene);
        var scopeFactory = new FakeScopeFactory();
        var navigator = CreateNavigator(loader, scopeFactory);

        try
        {
            var result = await navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("input"));

            Assert.That(result.Value, Is.EqualTo("completed"));
            Assert.That(module.InitializedWithoutRequest, Is.True);
            Assert.That(module.Request?.Value, Is.EqualTo("input"));
            Assert.That(module.Started, Is.True);
            Assert.That(module.Disposed, Is.True);
            Assert.That(scopeFactory.Scope.Disposed, Is.True);
            Assert.That(loader.UnloadedScene, Is.EqualTo(scene));
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }

    [Test]
    public void NavigateAsync_ReportsAnUnregisteredSceneAsRegistrationFailure()
    {
        var navigator = new SceneNavigator(
            new SceneRegistrationRegistry(),
            new FakeSceneLoader(default),
            new FakeScopeFactory(),
            new FakeLogger());

        var exception = Assert.ThrowsAsync<SceneNavigationException>(async () =>
            await navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("input")));

        Assert.That(exception!.Phase, Is.EqualTo(SceneNavigationPhase.Registration));
    }

    [Test]
    public async Task NavigateAsync_WhenTheLoadedSceneHasNoCompatibleRoot_CleansUpAndReportsRootDiscovery()
    {
        var scene = SceneManager.CreateScene("SceneNavigatorMissingRoot");
        var rootObject = new GameObject("NotASceneModule");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var loader = new FakeSceneLoader(scene);
        var scopeFactory = new FakeScopeFactory();
        var navigator = CreateNavigator(loader, scopeFactory);

        try
        {
            var exception = Assert.ThrowsAsync<SceneNavigationException>(async () =>
                await navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("input")));

            Assert.That(exception!.Phase, Is.EqualTo(SceneNavigationPhase.RootDiscovery));
            Assert.That(scopeFactory.Scope.Disposed, Is.True);
            Assert.That(loader.UnloadedScene, Is.EqualTo(scene));
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }

    [Test]
    public async Task NavigateAsync_WhenInitializationThrows_DisposesTheModuleScopeAndScene()
    {
        var scene = SceneManager.CreateScene("SceneNavigatorInitializationFailure");
        var rootObject = new GameObject("TestSceneRoot");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var module = rootObject.AddComponent<TestSceneModule>();
        module.Configure(TestSceneId, completeOnStart: false, throwOnInitialize: true);
        var loader = new FakeSceneLoader(scene);
        var scopeFactory = new FakeScopeFactory();
        var navigator = CreateNavigator(loader, scopeFactory);

        try
        {
            var exception = Assert.ThrowsAsync<SceneNavigationException>(async () =>
                await navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("input")));

            Assert.That(exception!.Phase, Is.EqualTo(SceneNavigationPhase.Initialization));
            Assert.That(module.Disposed, Is.True);
            Assert.That(scopeFactory.Scope.Disposed, Is.True);
            Assert.That(loader.UnloadedScene, Is.EqualTo(scene));
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }

    [Test]
    public async Task NavigateAsync_WhenCallerCancels_DisposesScopeAndUnloadsScene()
    {
        var scene = SceneManager.CreateScene("SceneNavigatorCancellation");
        var rootObject = new GameObject("TestSceneRoot");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var module = rootObject.AddComponent<TestSceneModule>();
        module.Configure(TestSceneId, completeOnStart: false);

        var loader = new FakeSceneLoader(scene);
        var scopeFactory = new FakeScopeFactory();
        var navigator = CreateNavigator(loader, scopeFactory);
        using var cancellation = new CancellationTokenSource();

        try
        {
            var navigation = navigator.NavigateAsync<TestRequest, TestResult>(
                TestSceneId,
                new TestRequest("input"),
                cancellation.Token);
            await Task.Yield();
            cancellation.Cancel();

            Assert.That(async () => await navigation, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(module.Disposed, Is.True);
            Assert.That(module.Context?.CancellationToken.IsCancellationRequested, Is.True);
            Assert.That(scopeFactory.Scope.Disposed, Is.True);
            Assert.That(loader.UnloadedScene, Is.EqualTo(scene));
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }

    [Test]
    public async Task NavigateAsync_RejectsAConcurrentNavigation()
    {
        var scene = SceneManager.CreateScene("SceneNavigatorConcurrency");
        var rootObject = new GameObject("TestSceneRoot");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var module = rootObject.AddComponent<TestSceneModule>();
        module.Configure(TestSceneId, completeOnStart: false);
        var navigator = CreateNavigator(new FakeSceneLoader(scene), new FakeScopeFactory());

        try
        {
            var first = navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("first"));
            await Task.Yield();

            Assert.That(
                async () => await navigator.NavigateAsync<TestRequest, TestResult>(TestSceneId, new TestRequest("second")),
                Throws.TypeOf<InvalidOperationException>());

            module.Complete(new TestResult("completed"));
            await first;
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }

    [Test]
    public async Task NavigateOverlayAsync_RejectsAConcurrentOverlay()
    {
        var scene = SceneManager.CreateScene("SceneOverlayConcurrency");
        var rootObject = new GameObject("TestSceneRoot");
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        var module = rootObject.AddComponent<TestSceneModule>();
        module.Configure(TestSceneId, completeOnStart: false);
        var navigator = CreateNavigator(new FakeSceneLoader(scene), new FakeScopeFactory());

        try
        {
            var first = navigator.NavigateOverlayAsync<TestRequest, TestResult>(
                TestSceneId,
                new TestRequest("first"));
            await Task.Yield();

            Assert.That(
                async () => await navigator.NavigateOverlayAsync<TestRequest, TestResult>(
                    TestSceneId,
                    new TestRequest("second")),
                Throws.TypeOf<InvalidOperationException>());

            module.Complete(new TestResult("completed"));
            await first;
        }
        finally
        {
            await DestroyTestSceneAsync(scene, rootObject);
        }
    }
    private static SceneNavigator CreateNavigator(FakeSceneLoader loader, FakeScopeFactory scopeFactory)
    {
        var registry = new SceneRegistrationRegistry();
        registry.Register(new SceneRegistration(TestSceneId, Location));
        return new SceneNavigator(registry, loader, scopeFactory, new FakeLogger());
    }

    private static async Task DestroyTestSceneAsync(Scene scene, GameObject rootObject)
    {
        if (rootObject != null)
        {
            UnityEngine.Object.DestroyImmediate(rootObject);
        }

        if (scene.IsValid() && scene.isLoaded)
        {
            var unloadOperation = SceneManager.UnloadSceneAsync(scene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                {
                    await Task.Yield();
                }
            }
        }
    }

    private sealed class TestRequest : SceneRequest
    {
        public TestRequest(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public override bool Equals(object obj) =>
            obj is TestRequest other && string.Equals(Value, other.Value, StringComparison.Ordinal);

        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
    }

    private sealed class TestResult : SceneResult
    {
        public TestResult(string value)
        {
            Value = value;
        }

        public string Value { get; }
    }

    private sealed class TestSceneModule : MonoBehaviour, ISceneModule<TestRequest, TestResult>
    {
        private readonly TaskCompletionSource<TestResult> _completion = new();
        private bool _completeOnStart;
        private bool _throwOnInitialize;

        public SceneId Id { get; private set; }

        public SceneModuleContext? Context { get; private set; }

        public TestRequest? Request { get; private set; }

        public bool InitializedWithoutRequest { get; private set; }

        public bool Started { get; private set; }

        public bool Disposed { get; private set; }

        public Task<TestResult> Completion => _completion.Task;

        public void Configure(SceneId id, bool completeOnStart, bool throwOnInitialize = false)
        {
            Id = id;
            _completeOnStart = completeOnStart;
            _throwOnInitialize = throwOnInitialize;
        }

        public void Initialize(SceneModuleContext context)
        {
            Context = context;
            InitializedWithoutRequest = true;

            if (_throwOnInitialize)
            {
                throw new InvalidOperationException("Initialization failure requested by test.");
            }
        }

        public void Initialize(SceneModuleContext context, TestRequest request)
        {
            if (!ReferenceEquals(Context, context))
            {
                throw new InvalidOperationException("Generic initialization must receive the original module context.");
            }

            Request = request;
        }

        public void Start()
        {
            Started = true;
            if (_completeOnStart)
            {
                Complete(new TestResult("completed"));
            }
        }

        public void Complete(TestResult result)
        {
            _completion.TrySetResult(result);
        }

        public void Dispose()
        {
            Disposed = true;
        }
    }

    private sealed class FakeSceneLoader : ISceneLoader
    {
        private readonly Scene _scene;

        public FakeSceneLoader(Scene scene)
        {
            _scene = scene;
        }

        public Scene UnloadedScene { get; private set; }

        public Task<Scene> LoadAdditiveAsync(string sceneLocation) => Task.FromResult(_scene);

        public Task UnloadAsync(Scene scene)
        {
            UnloadedScene = scene;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeScopeFactory : ISceneModuleScopeFactory
    {
        public FakeScope Scope { get; } = new();

        public ISceneModuleScope CreateScope() => Scope;
    }

    private sealed class FakeScope : ISceneModuleScope
    {
        public bool Disposed { get; private set; }

        public SceneModuleContext CreateContext(SceneId sceneId, CancellationToken cancellationToken) =>
            new(sceneId, cancellationToken, new FakeLogger());

        public void Dispose()
        {
            Disposed = true;
        }
    }

    private sealed class FakeLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message)
        {
        }

        public void Error(SceneId sceneId, string message, Exception exception)
        {
        }
    }
}
}