using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settlement.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class SettlementDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string SettlementScenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(SettlementSceneId.Value, SettlementScenePath));
        builder.SetEntryPoint(new SettlementDemoEntryPoint(builder.Navigator));
    }

    private sealed class SettlementDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public SettlementDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var processScores = new List<SettlementProcessScoreSnapshot>
            {
                new("雕刻", 100),
                new("打磨与上蜡", 100)
            };
            var result = await _navigator.NavigateAsync<SettlementRequest, SettlementResult>(
                SettlementSceneId.Value,
                new SettlementRequest("classic-inkstone", "经典端砚", 10, processScores),
                cancellationToken);

            Debug.Log(Describe(result));
        }

        private static string Describe(SettlementResult result)
        {
            if (result.Outcome == SettlementOutcome.Cancelled || result.FinishedInkstone == null)
            {
                return "Settlement completed with outcome 'Cancelled'. No finished inkstone was produced.";
            }

            return $"Settlement succeeded. Finished inkstone: '{result.FinishedInkstone.DisplayName}'. " +
                   $"Total score: {result.FinishedInkstone.TotalScore}. Persistence remains the caller's responsibility.";
        }
    }
}
}