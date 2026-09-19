using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class PolishingWaxingDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string PolishingWaxingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(PolishingWaxingSceneId.Value, PolishingWaxingScenePath));
        builder.SetEntryPoint(new PolishingWaxingDemoEntryPoint(builder.Navigator));
    }

    private sealed class PolishingWaxingDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public PolishingWaxingDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var process = new PolishingWaxingProcessSnapshot("classic-inkstone", "经典端砚");
            var result = await _navigator.NavigateAsync<PolishingWaxingRequest, PolishingWaxingResult>(
                PolishingWaxingSceneId.Value,
                new PolishingWaxingRequest(process),
                cancellationToken);

            Debug.Log(Describe(result, process));
        }

        private static string Describe(PolishingWaxingResult result, PolishingWaxingProcessSnapshot process)
        {
            if (result.Outcome == PolishingWaxingOutcome.Cancelled || !result.Score.HasValue)
            {
                return $"Polishing & Waxing completed with outcome 'Cancelled'. Route: '{process.RouteDisplayName}'. " +
                       $"Process: '{process.ProcessName}'.";
            }

            return $"Polishing & Waxing succeeded. Route: '{process.RouteDisplayName}'. " +
                   $"Process: '{process.ProcessName}'. Final score: {result.Score.Value}.";
        }
    }
}
}