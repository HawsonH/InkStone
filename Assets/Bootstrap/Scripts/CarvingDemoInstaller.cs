using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class CarvingDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string CarvingScenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(CarvingSceneId.Value, CarvingScenePath));
        builder.SetEntryPoint(new CarvingDemoEntryPoint(builder.Navigator));
    }

    private sealed class CarvingDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public CarvingDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var process = new CarvingProcessSnapshot("classic-inkstone", "经典端砚");
            var result = await _navigator.NavigateAsync<CarvingRequest, CarvingResult>(
                CarvingSceneId.Value,
                new CarvingRequest(process),
                cancellationToken);

            Debug.Log(Describe(result, process));
        }

        private static string Describe(CarvingResult result, CarvingProcessSnapshot process)
        {
            if (result.Outcome == CarvingOutcome.Cancelled || !result.Score.HasValue)
            {
                return $"Carving completed with outcome 'Cancelled'. Route: '{process.RouteDisplayName}'. " +
                       $"Process: '{process.ProcessName}'.";
            }

            return $"Carving succeeded. Route: '{process.RouteDisplayName}'. " +
                   $"Process: '{process.ProcessName}'. Final score: {result.Score.Value}.";
        }
    }
}
}