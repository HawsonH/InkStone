using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// Initial explicit scope implementation. New globally approved module capabilities are added to
/// <see cref="SceneModuleContext"/> as named members, never through service lookup.
/// </summary>
public sealed class DefaultSceneModuleScopeFactory : ISceneModuleScopeFactory
{
    private readonly ISceneModuleLogger _logger;

    public DefaultSceneModuleScopeFactory(ISceneModuleLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public ISceneModuleScope CreateScope() => new DefaultSceneModuleScope(_logger);

    private sealed class DefaultSceneModuleScope : ISceneModuleScope
    {
        private readonly ISceneModuleLogger _logger;
        private bool _isDisposed;

        public DefaultSceneModuleScope(ISceneModuleLogger logger)
        {
            _logger = logger;
        }

        public SceneModuleContext CreateContext(SceneId sceneId, CancellationToken cancellationToken)
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(DefaultSceneModuleScope));
            }
            return new SceneModuleContext(sceneId, cancellationToken, _logger);
        }

        public void Dispose()
        {
            _isDisposed = true;
        }
    }
}
}