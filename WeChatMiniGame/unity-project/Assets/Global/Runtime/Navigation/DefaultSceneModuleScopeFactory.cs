using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// Initial explicit scope implementation. New globally approved module capabilities are added to
/// <see cref="SceneModuleContext"/> as named members, never through service lookup.
/// </summary>
public sealed class DefaultSceneModuleScopeFactory : ISceneModuleScopeFactory
{
    private readonly ISceneModuleLogger _logger;
    private readonly ISceneFeedbackFactory _feedbackFactory;

    public DefaultSceneModuleScopeFactory(ISceneModuleLogger logger, ISceneFeedbackFactory feedbackFactory = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _feedbackFactory = feedbackFactory;
    }

    public ISceneModuleScope CreateScope() => new DefaultSceneModuleScope(_logger, _feedbackFactory);

    private sealed class DefaultSceneModuleScope : ISceneModuleScope
    {
        private readonly ISceneModuleLogger _logger;
        private bool _isDisposed;
        private readonly ISceneFeedbackFactory _feedbackFactory;
        private ISceneFeedback _feedback;

        public DefaultSceneModuleScope(ISceneModuleLogger logger, ISceneFeedbackFactory feedbackFactory)
        {
            _logger = logger;
            _feedbackFactory = feedbackFactory;
        }

        public SceneModuleContext CreateContext(SceneId sceneId, CancellationToken cancellationToken)
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(DefaultSceneModuleScope));
            }
            _feedback ??= _feedbackFactory?.CreateFeedback(cancellationToken) ?? NullSceneFeedback.Instance;
            return new SceneModuleContext(sceneId, cancellationToken, _logger, _feedback);
        }

        public void Dispose()
        {
            _isDisposed = true;
            _feedback?.Dispose();
        }
    }
}
}
